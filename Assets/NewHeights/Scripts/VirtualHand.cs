using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace NewHeights
{
    public class VirtualHand : MonoBehaviour
    {
        public GameObject handModel;
        public Material skin;
        public bool left = true;
        public GameObject hideWhenActive;
        public Vector3 palmOffset = new Vector3(0.032f, -0.01f, -0.02f);
        public Vector3 tilt = new Vector3(-15f, 0f, 0f);
        public Material sleeve;

        public Transform Wrist { get; private set; }

        readonly List<(Transform bone, Quaternion rest, int finger, int joint)> _bones = new List<(Transform, Quaternion, int, int)>();
        InputAction _grip, _trigger;
        float _gripValue, _triggerValue;

        static readonly string[] Fingers = { "Thumb", "Index", "Middle", "Ring", "Little" };
        static readonly string[] Joints = { "Metacarpal", "Proximal", "Intermediate", "Distal" };

        void Start()
        {
            if (!handModel) return;
            if (hideWhenActive) hideWhenActive.SetActive(false);

            var model = Instantiate(handModel, transform);
            model.name = left ? "Left Hand Model" : "Right Hand Model";
            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (skin) smr.sharedMaterial = skin;
                smr.shadowCastingMode = ShadowCastingMode.On;
                smr.updateWhenOffscreen = true;
            }

            string p = left ? "L_" : "R_";
            Wrist = Find(model.transform, p + "Wrist");
            if (sleeve) BuildSleeve();
            var palmSide = left ? -1f : 1f;
            var rot = Quaternion.Euler(tilt) * Quaternion.Euler(0, 0, left ? 90f : -90f);
            var offset = new Vector3(palmOffset.x * palmSide, palmOffset.y, palmOffset.z);
            var wristLocal = model.transform.InverseTransformPoint(Wrist.position);
            model.transform.localRotation = rot;
            model.transform.localPosition = offset - rot * wristLocal - rot * new Vector3(0, 0, 0.048f);

            for (int f = 0; f < Fingers.Length; f++)
            for (int j = 0; j < Joints.Length; j++)
            {
                var bone = Find(model.transform, p + Fingers[f] + Joints[j]);
                if (bone) _bones.Add((bone, bone.localRotation, f, j));
            }

            string hand = left ? "{LeftHand}" : "{RightHand}";
            _grip = new InputAction("Grip", InputActionType.Value, $"<XRController>{hand}/grip");
            _trigger = new InputAction("Trigger", InputActionType.Value, $"<XRController>{hand}/trigger");
            _grip.Enable();
            _trigger.Enable();
        }

        void BuildSleeve()
        {
            var cuff = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cuff.name = "Sleeve";
            Destroy(cuff.GetComponent<Collider>());
            cuff.transform.SetParent(Wrist, false);
            var ls = Wrist.lossyScale;
            cuff.transform.localPosition = new Vector3(0, -0.006f / ls.y, -0.1f / ls.z);
            cuff.transform.localRotation = Quaternion.Euler(90, 0, 0);
            cuff.transform.localScale = new Vector3(0.072f / ls.x, 0.11f / ls.z, 0.064f / ls.y);
            var r = cuff.GetComponent<MeshRenderer>();
            r.sharedMaterial = sleeve;
            r.shadowCastingMode = ShadowCastingMode.On;
        }

        static Transform Find(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        void OnDestroy()
        {
            _grip?.Dispose();
            _trigger?.Dispose();
        }

        void LateUpdate()
        {
            if (_bones.Count == 0) return;
            _gripValue = Mathf.Lerp(_gripValue, _grip.ReadValue<float>(), 18f * Time.deltaTime);
            _triggerValue = Mathf.Lerp(_triggerValue, _trigger.ReadValue<float>(), 18f * Time.deltaTime);

            float wrap = Mathf.Lerp(0.6f, 1f, _gripValue);
            float index = Mathf.Lerp(0.25f, 0.95f, _triggerValue);
            float thumb = Mathf.Lerp(0.35f, 0.75f, Mathf.Max(_gripValue, _triggerValue));

            foreach (var (bone, rest, finger, joint) in _bones)
            {
                float curl = finger == 0 ? thumb : finger == 1 ? index : wrap;
                float angle = finger == 0
                    ? (joint == 1 ? 25f : joint == 3 ? 35f : 0f) * curl
                    : (joint == 1 ? 68f : joint == 2 ? 82f : joint == 3 ? 50f : 0f) * curl;
                bone.localRotation = rest * Quaternion.Euler(angle, 0, 0);
            }
        }
    }
}
