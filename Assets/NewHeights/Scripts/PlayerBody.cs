using UnityEngine;
using UnityEngine.Rendering;

namespace NewHeights
{
    public class PlayerBody : MonoBehaviour
    {
        public Material shirt, pants, shoes, skin;
        public Transform leftController, rightController;
        public LayerMask groundMask = ~0;

        const float UpperArm = 0.29f, Forearm = 0.27f, Thigh = 0.44f, Shin = 0.43f;
        const float TorsoLength = 0.52f, ShoulderWidth = 0.19f, HipWidth = 0.1f;

        Material _sole;
        Transform _root, _torso, _hips, _lHand, _rHand, _lShoe, _rShoe;
        Transform _lUpper, _lFore, _rUpper, _rFore, _lThigh, _lShin, _rThigh, _rShin;
        Vector3 _lFoot, _rFoot;
        float _yaw;
        bool _init;

        void Start()
        {
            _root = new GameObject("Player Body").transform;
            _sole = shoes ? new Material(shoes) : null;
            if (_sole)
            {
                _sole.color = new Color(0.88f, 0.88f, 0.85f);
                if (_sole.HasProperty("_BaseColor")) _sole.SetColor("_BaseColor", new Color(0.88f, 0.88f, 0.85f));
            }
            _torso = Piece(PrimitiveType.Capsule, shirt, "Torso");
            _hips = Piece(PrimitiveType.Capsule, pants, "Hips");
            _lUpper = Piece(PrimitiveType.Capsule, shirt, "Left Upper Arm");
            _rUpper = Piece(PrimitiveType.Capsule, shirt, "Right Upper Arm");
            _lFore = Piece(PrimitiveType.Capsule, skin, "Left Forearm");
            _rFore = Piece(PrimitiveType.Capsule, skin, "Right Forearm");
            _lHand = Piece(PrimitiveType.Sphere, skin, "Left Hand");
            _rHand = Piece(PrimitiveType.Sphere, skin, "Right Hand");
            _lThigh = Piece(PrimitiveType.Capsule, pants, "Left Thigh");
            _rThigh = Piece(PrimitiveType.Capsule, pants, "Right Thigh");
            _lShin = Piece(PrimitiveType.Capsule, pants, "Left Shin");
            _rShin = Piece(PrimitiveType.Capsule, pants, "Right Shin");
            _lShoe = Shoe("Left Shoe");
            _rShoe = Shoe("Right Shoe");
        }

        Transform Piece(PrimitiveType type, Material mat, string name)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(_root, false);
            var r = go.GetComponent<MeshRenderer>();
            if (mat) r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            return go.transform;
        }

        Transform Shoe(string name)
        {
            var shoe = new GameObject(name).transform;
            shoe.SetParent(_root, false);
            Sub(PrimitiveType.Cube, shoe, new Vector3(0, 0.035f, -0.02f), new Vector3(0.1f, 0.07f, 0.22f), shoes);
            Sub(PrimitiveType.Sphere, shoe, new Vector3(0, 0.035f, 0.09f), new Vector3(0.1f, 0.07f, 0.1f), shoes);
            Sub(PrimitiveType.Cube, shoe, new Vector3(0, 0.006f, 0.01f), new Vector3(0.108f, 0.012f, 0.3f), _sole);
            return shoe;
        }

        void Sub(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            if (mat) r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }

        static void Limb(Transform t, Vector3 a, Vector3 b, float thickness, Vector3 up)
        {
            var d = b - a;
            float len = Mathf.Max(d.magnitude, 0.01f);
            t.position = (a + b) * 0.5f;
            var forward = Vector3.ProjectOnPlane(up, d / len);
            t.rotation = forward.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(forward, d / len) : Quaternion.FromToRotation(Vector3.up, d / len);
            t.localScale = new Vector3(thickness, len * 0.5f + thickness * 0.25f, thickness);
        }

        static Vector3 Joint(Vector3 a, Vector3 c, float l1, float l2, Vector3 hint)
        {
            var ac = c - a;
            float d = Mathf.Clamp(ac.magnitude, 0.01f, l1 + l2 - 0.001f);
            var dir = ac.normalized;
            float x = (l1 * l1 - l2 * l2 + d * d) / (2 * d);
            float h = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x));
            var perp = hint - a;
            perp -= dir * Vector3.Dot(perp, dir);
            perp = perp.sqrMagnitude < 1e-6f ? Vector3.Cross(dir, Vector3.right).normalized : perp.normalized;
            return a + dir * x + perp * h;
        }

        static Vector3 Reach(Vector3 a, Vector3 c, float max)
        {
            var d = c - a;
            return d.magnitude > max ? a + d.normalized * max : c;
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (!cam || !_root) return;

            var head = cam.transform.position;
            float camYaw = cam.transform.eulerAngles.y;
            if (!_init || Mathf.Abs(Mathf.DeltaAngle(_yaw, camYaw)) > 40f)
                _yaw = _init ? Mathf.MoveTowardsAngle(_yaw, camYaw, 200f * Time.deltaTime) : camYaw;

            var rot = Quaternion.Euler(0, _yaw, 0);
            var fwd = rot * Vector3.forward;
            var right = rot * Vector3.right;

            float floor = FindFloor(head);

            var neck = head + Vector3.down * 0.2f - fwd * 0.11f;
            float pelvisY = Mathf.Max(neck.y - TorsoLength, floor + 0.25f);
            var pelvis = new Vector3(neck.x, pelvisY, neck.z) - fwd * 0.02f;
            var spineUp = (neck - pelvis).normalized;

            _torso.position = Vector3.Lerp(pelvis, neck, 0.55f);
            _torso.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(fwd, spineUp), spineUp);
            _torso.localScale = new Vector3(0.36f, (neck - pelvis).magnitude * 0.5f + 0.06f, 0.2f);
            _hips.position = pelvis + spineUp * 0.04f;
            _hips.rotation = rot * Quaternion.Euler(0, 0, 90);
            _hips.localScale = new Vector3(0.2f, 0.18f, 0.19f);

            Arm(neck, right, fwd, -1f, leftController, _lUpper, _lFore, _lHand);
            Arm(neck, right, fwd, 1f, rightController, _rUpper, _rFore, _rHand);

            var lTarget = new Vector3(pelvis.x, floor, pelvis.z) - right * HipWidth + fwd * 0.04f;
            var rTarget = new Vector3(pelvis.x, floor, pelvis.z) + right * HipWidth + fwd * 0.04f;
            if (!_init) { _lFoot = lTarget; _rFoot = rTarget; }
            Step(ref _lFoot, lTarget);
            Step(ref _rFoot, rTarget);

            Leg(pelvis - right * HipWidth, _lFoot, fwd, rot, _lThigh, _lShin, _lShoe);
            Leg(pelvis + right * HipWidth, _rFoot, fwd, rot, _rThigh, _rShin, _rShoe);
            _init = true;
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

        void Step(ref Vector3 foot, Vector3 target)
        {
            var flat = target - foot;
            flat.y = 0;
            if (flat.magnitude > 0.2f || Mathf.Abs(target.y - foot.y) > 0.15f)
                foot = Vector3.MoveTowards(foot, target, 2.5f * Time.deltaTime + flat.magnitude * 6f * Time.deltaTime);
            foot.y = Mathf.Lerp(foot.y, target.y, 12f * Time.deltaTime);
        }

        void Arm(Vector3 neck, Vector3 right, Vector3 fwd, float side, Transform controller, Transform upper, Transform fore, Transform hand)
        {
            var shoulder = neck + Vector3.down * 0.06f + right * side * ShoulderWidth;
            Vector3 wrist;
            Quaternion handRot;
            var virtualHand = controller ? controller.GetComponent<VirtualHand>() : null;
            if (virtualHand && virtualHand.Wrist)
            {
                handRot = virtualHand.Wrist.rotation;
                wrist = virtualHand.Wrist.position + handRot * new Vector3(0, -0.006f, 0.04f);
                if (hand.gameObject.activeSelf) hand.gameObject.SetActive(false);
            }
            else if (controller && controller.gameObject.activeInHierarchy)
            {
                handRot = controller.rotation;
                wrist = controller.position + handRot * new Vector3(0, -0.025f, -0.085f);
            }
            else
            {
                handRot = Quaternion.LookRotation(fwd);
                wrist = shoulder + Vector3.down * 0.5f + fwd * 0.12f;
            }
            wrist = Reach(shoulder, wrist, UpperArm + Forearm);
            var elbow = Joint(shoulder, wrist, UpperArm, Forearm, shoulder + Vector3.down * 0.4f + right * side * 0.25f - fwd * 0.25f);
            Limb(upper, shoulder, elbow, 0.1f, fwd);
            Limb(fore, elbow, wrist, 0.085f, fwd);
            hand.position = wrist + handRot * new Vector3(0, -0.005f, 0.045f);
            hand.rotation = handRot;
            hand.localScale = new Vector3(0.075f, 0.09f, 0.11f);
        }

        void Leg(Vector3 hip, Vector3 foot, Vector3 fwd, Quaternion rot, Transform thigh, Transform shin, Transform shoe)
        {
            var ankle = foot + Vector3.up * 0.08f;
            var knee = Joint(hip, ankle, Thigh, Shin, hip + fwd * 0.6f + Vector3.down * 0.2f);
            if ((ankle - hip).magnitude >= Thigh + Shin) knee = Vector3.Lerp(hip, ankle, Thigh / (Thigh + Shin));
            Limb(thigh, hip, knee, 0.15f, fwd);
            Limb(shin, knee, ankle, 0.11f, fwd);
            shoe.SetPositionAndRotation(foot, rot);
        }

        void OnDestroy()
        {
            if (_root) Destroy(_root.gameObject);
        }
    }
}
