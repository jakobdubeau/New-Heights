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
        Vector3 _plantL, _plantR;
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

            var pelvis = _body.position;
            var targetL = new Vector3(pelvis.x, floor, pelvis.z) - right * _hipHalfWidth * s;
            var targetR = new Vector3(pelvis.x, floor, pelvis.z) + right * _hipHalfWidth * s;
            if (!_ready) { _plantL = targetL; _plantR = targetR; }
            Step(ref _plantL, targetL);
            Step(ref _plantR, targetR);

            Leg(_upperLegL, _lowerLegL, _ankleL, _footL, _footRestL, _plantL, fwd, rot);
            Leg(_upperLegR, _lowerLegR, _ankleR, _footR, _footRestR, _plantR, fwd, rot);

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

        void Leg(Transform upper, Transform lower, Transform ankle, Transform foot, Quaternion footRest, Vector3 plant, Vector3 fwd, Quaternion rot)
        {
            var ankleTarget = plant + Vector3.up * _footHeight * Scale;
            Solve(upper, lower, ankle, ankleTarget, upper.position + fwd + Vector3.down * 0.3f);
            foot.SetPositionAndRotation(ankleTarget, rot * footRest);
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

        void Step(ref Vector3 foot, Vector3 target)
        {
            var flat = target - foot;
            flat.y = 0;
            if (flat.magnitude > 1.2f)
            {
                foot = target;
                return;
            }
            if (flat.magnitude > 0.22f || Mathf.Abs(target.y - foot.y) > 0.15f)
                foot = Vector3.MoveTowards(foot, target, (2.5f + flat.magnitude * 6f) * Time.deltaTime);
            foot.y = Mathf.Lerp(foot.y, target.y, 12f * Time.deltaTime);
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
