using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace NewHeights
{
    public class CharacterBody : MonoBehaviour
    {
        public GameObject characterPrefab;
        public Transform leftController, rightController;
        public LayerMask groundMask = ~0;
        public float defaultEyeHeight = 1.62f;
        public Vector3 eyeOffsetUnits = new Vector3(0f, 0.42f, 0.62f);
        const float StepThreshold = 0.34f;
        const float TurnThreshold = 40f;
        public float stepHeight = 0.09f;
        public Footsteps footsteps;

        class FootState
        {
            public Vector3 planted, from, to;
            public float yaw, fromYaw, toYaw, t = 1f, duration = 0.28f, idle;
            public bool audible;
            public bool Moving => t < 1f;
        }

        Transform _root, _body, _head;
        Transform _upperArmL, _lowerArmL, _palmL, _upperArmR, _lowerArmR, _palmR;
        Transform _knuckleL, _fingersL, _thumb1L, _thumb2L, _knuckleR, _fingersR, _thumb1R, _thumb2R;
        float _handLength, _gripL, _gripR, _triggerL, _triggerR;
        InputAction _gripActL, _gripActR, _trigActL, _trigActR;
        Transform _upperLegL, _lowerLegL, _ankleL, _footL, _upperLegR, _lowerLegR, _ankleR, _footR;
        readonly List<(Transform t, Vector3 pos, Quaternion rot, Vector3 scale)> _rest = new List<(Transform, Vector3, Quaternion, Vector3)>();

        Vector3 _eyeLocal, _bodyLocal;
        Quaternion _footRestL, _footRestR;
        float _footHeight, _hipHalfWidth;
        readonly FootState _left = new FootState(), _right = new FootState();
        Vector3 _lastHead, _velocity;
        float _rawSpeed;
        bool _lastWasLeft;
        float _bob;
        float _yaw, _calibration;
        int _calibrationFrames;
        bool _ready;

        void Start()
        {
            if (!characterPrefab) return;
            _root = Instantiate(characterPrefab).transform;
            _root.name = "Player Character";
            foreach (var r in _root.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = ShadowCastingMode.On;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
            }
            foreach (var a in _root.GetComponentsInChildren<Animator>()) a.enabled = false;

            _body = Find("Body");
            _head = Find("Head");
            _upperArmL = Find("UpperArm.L"); _lowerArmL = Find("LowerArm.L"); _palmL = Find("Palm.L");
            _upperArmR = Find("UpperArm.R"); _lowerArmR = Find("LowerArm.R"); _palmR = Find("Palm.R");
            _knuckleL = Find("MiddleHand.L"); _fingersL = Find("Fingers.L"); _thumb1L = Find("Thumb1.L"); _thumb2L = Find("Thumb2.L");
            _knuckleR = Find("MiddleHand.R"); _fingersR = Find("Fingers.R"); _thumb1R = Find("Thumb1.R"); _thumb2R = Find("Thumb2.R");
            _gripActL = Bind("<XRController>{LeftHand}/grip");
            _gripActR = Bind("<XRController>{RightHand}/grip");
            _trigActL = Bind("<XRController>{LeftHand}/trigger");
            _trigActR = Bind("<XRController>{RightHand}/trigger");
            _upperLegL = Find("UpperLeg.L"); _lowerLegL = Find("LowerLeg.L"); _ankleL = Find("LowerLeg.L_end"); _footL = Find("Foot.L");
            _upperLegR = Find("UpperLeg.R"); _lowerLegR = Find("LowerLeg.R"); _ankleR = Find("LowerLeg.R_end"); _footR = Find("Foot.R");
            if (!_body || !_head || !_palmL || !_palmR || !_footL || !_footR) { Destroy(_root.gameObject); return; }

            foreach (var t in _root.GetComponentsInChildren<Transform>())
                _rest.Add((t, t.localPosition, t.localRotation, t.localScale));

            _root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            _root.localScale = Vector3.one;
            _bodyLocal = _root.InverseTransformPoint(_body.position);
            _eyeLocal = _root.InverseTransformPoint(_head.position) + eyeOffsetUnits;
            _footRestL = _footL.rotation;
            _footRestR = _footR.rotation;
            _footHeight = _footL.position.y;
            _hipHalfWidth = Mathf.Abs(_root.InverseTransformPoint(_upperLegL.position).x);
            var fingerEnd = Find("Fingers.L_end");
            _handLength = fingerEnd ? Vector3.Distance(_palmL.position, fingerEnd.position) : 0.5f;
            SetScale(defaultEyeHeight);
            if (!footsteps) footsteps = GetComponent<Footsteps>();
        }

        static InputAction Bind(string path)
        {
            var a = new InputAction(type: InputActionType.Value, binding: path);
            a.Enable();
            return a;
        }

        Transform Find(string name)
        {
            foreach (var t in _root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        void SetScale(float eyeHeight)
        {
            _root.localScale = Vector3.one * (eyeHeight / Mathf.Max(0.1f, _eyeLocal.y));
        }

        float Scale => _root.localScale.y;

        void ResetPose()
        {
            foreach (var (t, pos, rot, scale) in _rest)
            {
                if (t == _root) continue;
                t.localPosition = pos;
                t.localRotation = rot;
                t.localScale = scale;
            }
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (!_root || !cam) return;

            var head = cam.transform.position;
            float floor = FindFloor(head);

            if (_calibrationFrames < 30)
            {
                _calibrationFrames++;
                _calibration = Mathf.Max(_calibration, head.y - floor);
                if (_calibrationFrames == 30 && _calibration > 0.9f) SetScale(_calibration);
            }

            float camYaw = cam.transform.eulerAngles.y;
            if (!_ready) _yaw = camYaw;
            float excess = Mathf.Abs(Mathf.DeltaAngle(_yaw, camYaw)) - 25f;
            if (excess > 0f) _yaw = Mathf.MoveTowardsAngle(_yaw, camYaw, excess * Mathf.Clamp01(8f * Time.deltaTime) + excess * 0.2f);
            var rot = Quaternion.Euler(0, _yaw, 0);
            var fwd = rot * Vector3.forward;
            var right = rot * Vector3.right;

            ResetPose();
            float s = Scale;
            var eyeFlat = rot * new Vector3(_eyeLocal.x, 0, _eyeLocal.z) * s;
            _root.SetPositionAndRotation(new Vector3(head.x, floor, head.z) - eyeFlat, rot);

            var bodyTarget = head - rot * ((_eyeLocal - _bodyLocal) * s);
            bodyTarget.y = Mathf.Min(bodyTarget.y, floor + _bodyLocal.y * s);
            _body.position = bodyTarget;

            _head.localScale = Vector3.one * 0.0001f;

            var flatHead = new Vector3(head.x, 0, head.z);
            var moved = flatHead - _lastHead;
            _lastHead = flatHead;
            bool teleported = moved.magnitude > 0.8f;
            _rawSpeed = !teleported && Time.deltaTime > 0f ? moved.magnitude / Time.deltaTime : 0f;
            if (!teleported && Time.deltaTime > 0f)
                _velocity = Vector3.Lerp(_velocity, moved / Time.deltaTime, Mathf.Clamp01((_rawSpeed < 0.05f ? 30f : 10f) * Time.deltaTime));
            if (teleported) _velocity = Vector3.zero;

            var pelvis = _body.position;
            var ground = new Vector3(pelvis.x, floor, pelvis.z);
            var homeL = ground - right * _hipHalfWidth * s + fwd * 0.02f;
            var homeR = ground + right * _hipHalfWidth * s + fwd * 0.02f;
            if (!_ready || teleported)
            {
                Plant(_left, homeL, _yaw, teleported);
                Plant(_right, homeR, _yaw, false);
            }
            UpdateFeet(homeL, homeR, head.y);

            float bob = (_left.Moving ? Mathf.Sin(_left.t * Mathf.PI) : 0f) + (_right.Moving ? Mathf.Sin(_right.t * Mathf.PI) : 0f);
            _bob = Mathf.Lerp(_bob, bob, Mathf.Clamp01(12f * Time.deltaTime));
            _body.position += Vector3.down * 0.025f * _bob * Mathf.Clamp01(_velocity.magnitude);

            float drop = Mathf.Max(HipDrop(_upperLegL, _lowerLegL, _ankleL, _left), HipDrop(_upperLegR, _lowerLegR, _ankleR, _right));
            _body.position += Vector3.down * Mathf.Min(drop, 0.12f);

            Leg(_upperLegL, _lowerLegL, _ankleL, _footL, _footRestL, _left, fwd);
            Leg(_upperLegR, _lowerLegR, _ankleR, _footR, _footRestR, _right, fwd);

            float k = Mathf.Clamp01(14f * Time.deltaTime);
            _gripL = Mathf.Lerp(_gripL, _gripActL.ReadValue<float>(), k);
            _gripR = Mathf.Lerp(_gripR, _gripActR.ReadValue<float>(), k);
            _triggerL = Mathf.Lerp(_triggerL, _trigActL.ReadValue<float>(), k);
            _triggerR = Mathf.Lerp(_triggerR, _trigActR.ReadValue<float>(), k);
            Arm(_upperArmL, _lowerArmL, _palmL, leftController, -1f, fwd, right);
            Arm(_upperArmR, _lowerArmR, _palmR, rightController, 1f, fwd, right);
            Fingers(_knuckleL, _fingersL, _thumb1L, _thumb2L, _gripL, _triggerL);
            Fingers(_knuckleR, _fingersR, _thumb1R, _thumb2R, _gripR, _triggerR);
            _ready = true;
        }

        void Plant(FootState f, Vector3 at, float yaw, bool sound)
        {
            f.planted = f.from = f.to = at;
            f.yaw = f.fromYaw = f.toYaw = yaw;
            f.t = 1f;
            if (sound && footsteps) footsteps.PlayAt(at, 1.1f);
        }

        void UpdateFeet(Vector3 homeL, Vector3 homeR, float headY)
        {
            Advance(_left);
            Advance(_right);

            float speed = new Vector3(_velocity.x, 0, _velocity.z).magnitude;
            float duration = Mathf.Lerp(0.36f, 0.3f, Mathf.Clamp01(speed / 1.6f));
            var flatVel = new Vector3(_velocity.x, 0, _velocity.z);
            var lead = flatVel * duration + (speed > 0.01f ? flatVel / speed * Mathf.Min(0.2f, speed * 0.18f) : Vector3.zero);

            float errL = Error(_left, homeL, speed);
            float errR = Error(_right, homeR, speed);
            bool busyL = _left.Moving && (_left.t < 0.85f || errR < StepThreshold * 2f);
            bool busyR = _right.Moving && (_right.t < 0.85f || errL < StepThreshold * 2f);

            bool walking = speed > 0.25f && _rawSpeed > 0.1f;
            if (walking)
            {
                if (_lastWasLeft && !_left.Moving && errR <= 0f) errR = 0.01f;
                if (!_lastWasLeft && !_right.Moving && errL <= 0f) errL = 0.01f;
                if (_lastWasLeft && errL < StepThreshold * 2.5f) errL = 0f;
                if (!_lastWasLeft && errR < StepThreshold * 2.5f) errR = 0f;
            }
            bool wantL = !_left.Moving && !busyR && errL > 0f;
            bool wantR = !_right.Moving && !busyL && errR > 0f;
            if (wantL && wantR)
            {
                if (_lastWasLeft) wantL = false;
                else wantR = false;
            }
            if (wantL)
            {
                Begin(_left, homeL + lead, duration, headY);
                _lastWasLeft = true;
            }
            else if (wantR)
            {
                Begin(_right, homeR + lead, duration, headY);
                _lastWasLeft = false;
            }
        }

        float Error(FootState f, Vector3 home, float speed)
        {
            var d = home - f.planted;
            d.y = 0;
            float dist = d.magnitude;
            float turn = Mathf.Abs(Mathf.DeltaAngle(f.yaw, _yaw));
            f.idle = f.Moving ? 0f : f.idle + Time.deltaTime;
            bool settle = speed < 0.15f && f.idle > 0.5f && (dist > 0.1f || turn > 12f);
            bool needs = settle || dist > StepThreshold || turn > TurnThreshold || Mathf.Abs(home.y - f.planted.y) > 0.12f;
            return needs ? dist + turn * 0.005f : 0f;
        }

        void Begin(FootState f, Vector3 target, float duration, float headY)
        {
            target.y = FindFloor(new Vector3(target.x, headY, target.z));
            f.from = f.planted;
            f.to = target;
            f.fromYaw = f.yaw;
            f.toYaw = _yaw;
            f.t = 0f;
            f.duration = duration;
            var stride = target - f.from;
            stride.y = 0;
            f.audible = _rawSpeed > 0.2f && stride.magnitude > 0.18f;
        }

        void Advance(FootState f)
        {
            if (!f.Moving) return;
            f.t = Mathf.Min(1f, f.t + Time.deltaTime / f.duration);
            float e = Mathf.SmoothStep(0f, 1f, f.t);
            f.planted = Vector3.Lerp(f.from, f.to, e);
            f.yaw = Mathf.LerpAngle(f.fromYaw, f.toYaw, e);
            if (!f.Moving && f.audible && footsteps) footsteps.PlayAt(f.to, 1f);
        }

        float HipDrop(Transform upper, Transform lower, Transform ankle, FootState f)
        {
            float length = (Vector3.Distance(upper.position, lower.position) + Vector3.Distance(lower.position, ankle.position)) * 0.985f;
            var target = f.planted + Vector3.up * _footHeight * Scale;
            var hip = upper.position;
            float h = new Vector2(hip.x - target.x, hip.z - target.z).magnitude;
            if (h >= length) return 0.12f;
            float neededY = target.y + Mathf.Sqrt(length * length - h * h);
            return Mathf.Max(0f, hip.y - neededY);
        }

        void Leg(Transform upper, Transform lower, Transform ankle, Transform foot, Quaternion footRest, FootState f, Vector3 fwd)
        {
            float lift = f.Moving ? Mathf.Sin(f.t * Mathf.PI) : 0f;
            float stride = Vector3.Distance(new Vector3(f.from.x, 0, f.from.z), new Vector3(f.to.x, 0, f.to.z));
            float height = stepHeight * Mathf.Clamp01(0.4f + stride * 2f);
            var footPos = f.planted + Vector3.up * lift * height;
            var footRot = Quaternion.Euler(0, f.yaw, 0);
            float pitch = f.Moving ? Mathf.Sin(f.t * Mathf.PI * 2f) * -14f * Mathf.Clamp01(stride * 3f) : 0f;
            var footRight = footRot * Vector3.right;
            var ankleTarget = footPos + Vector3.up * _footHeight * Scale;
            Solve(upper, lower, ankle, ankleTarget, upper.position + (footRot * Vector3.forward) + Vector3.down * 0.3f);
            foot.SetPositionAndRotation(ankle.position, Quaternion.AngleAxis(pitch, footRight) * footRot * footRest);
        }

        void Arm(Transform upper, Transform lower, Transform palm, Transform controller, float side, Vector3 fwd, Vector3 right)
        {
            if (!controller || !controller.gameObject.activeInHierarchy) return;
            var basis = SimulatorSpawner.Active ? Quaternion.LookRotation(fwd, Vector3.up) : controller.rotation;
            var cFwd = basis * Vector3.forward;
            var cRight = basis * Vector3.right;
            var fingersDir = Quaternion.AngleAxis(30f, cRight) * cFwd;
            var backDir = Vector3.ProjectOnPlane(cRight * side, fingersDir).normalized;
            var palmRot = Quaternion.LookRotation(backDir, fingersDir);
            float hand = _handLength * Scale;
            var wrist = controller.position - fingersDir * hand * 0.35f + backDir * 0.015f;

            var hint = upper.position + Vector3.down * 0.35f + right * side * 0.25f - fwd * 0.3f;
            float reach = Vector3.Distance(upper.position, lower.position) + Vector3.Distance(lower.position, palm.position);
            float need = Vector3.Distance(upper.position, wrist);
            if (need > reach * 0.98f)
            {
                var sc = upper.localScale;
                sc.y *= Mathf.Min(need / (reach * 0.98f), 1.8f);
                upper.localScale = sc;
            }
            Solve(upper, lower, palm, wrist, hint);
            palm.rotation = palmRot;
        }

        static void Fingers(Transform knuckle, Transform fingers, Transform thumb1, Transform thumb2, float grip, float trigger)
        {
            float curl = Mathf.Lerp(0.35f, 1f, Mathf.Max(grip, trigger * 0.6f));
            if (knuckle) knuckle.localRotation *= Quaternion.Euler(-45f * curl, 0, 0);
            if (fingers) fingers.localRotation *= Quaternion.Euler(-70f * curl, 0, 0);
            float t = Mathf.Lerp(0.2f, 0.8f, Mathf.Max(grip, trigger));
            if (thumb2) thumb2.localRotation *= Quaternion.Euler(-30f * t, 0, 0);
        }

        static void Solve(Transform a, Transform b, Transform c, Vector3 target, Vector3 hint)
        {
            float l1 = Vector3.Distance(a.position, b.position);
            float l2 = Vector3.Distance(b.position, c.position);
            var ac = target - a.position;
            float d = Mathf.Clamp(ac.magnitude, 0.01f, l1 + l2 - 0.0005f);
            var dir = ac.normalized;
            float x = (l1 * l1 - l2 * l2 + d * d) / (2 * d);
            float h = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x));
            var perp = hint - a.position;
            perp -= dir * Vector3.Dot(perp, dir);
            perp = perp.sqrMagnitude < 1e-6f ? Vector3.Cross(dir, Vector3.right).normalized : perp.normalized;
            var elbow = a.position + dir * x + perp * h;
            a.rotation = Quaternion.FromToRotation(b.position - a.position, elbow - a.position) * a.rotation;
            b.rotation = Quaternion.FromToRotation(c.position - b.position, target - b.position) * b.rotation;
        }

        float FindFloor(Vector3 from)
        {
            float floor = transform.position.y, best = float.MaxValue;
            foreach (var h in Physics.RaycastAll(from, Vector3.down, 3f, groundMask, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (h.collider.attachedRigidbody && !h.collider.attachedRigidbody.isKinematic) continue;
                if (h.distance < best)
                {
                    best = h.distance;
                    floor = h.point.y;
                }
            }
            return floor;
        }

        void OnDestroy()
        {
            if (_root) Destroy(_root.gameObject);
            _gripActL?.Dispose();
            _gripActR?.Dispose();
            _trigActL?.Dispose();
            _trigActR?.Dispose();
        }
    }
}
