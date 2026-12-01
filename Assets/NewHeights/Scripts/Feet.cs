using UnityEngine;

namespace NewHeights
{
    public class Feet : MonoBehaviour
    {
        public Material material;
        public float turnThreshold = 35f;

        Transform _feet;
        float _yaw;

        void Start()
        {
            _feet = new GameObject("Feet").transform;
            foreach (float side in new[] { -1f, 1f })
            {
                var shoe = new GameObject(side < 0 ? "Left Shoe" : "Right Shoe").transform;
                shoe.SetParent(_feet, false);
                shoe.localPosition = new Vector3(side * 0.1f, 0, 0);
                shoe.localRotation = Quaternion.Euler(0, side * 6f, 0);
                Part(PrimitiveType.Cube, shoe, new Vector3(0, 0.035f, -0.02f), new Vector3(0.1f, 0.07f, 0.22f));
                Part(PrimitiveType.Sphere, shoe, new Vector3(0, 0.035f, 0.09f), new Vector3(0.1f, 0.07f, 0.1f));
                Part(PrimitiveType.Cube, shoe, new Vector3(0, 0.1f, -0.08f), new Vector3(0.09f, 0.09f, 0.09f));
            }
            var cam = Camera.main;
            if (cam) _yaw = cam.transform.eulerAngles.y;
        }

        void Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (material) go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (!cam || !_feet) return;

            float camYaw = cam.transform.eulerAngles.y;
            if (Mathf.Abs(Mathf.DeltaAngle(_yaw, camYaw)) > turnThreshold)
                _yaw = Mathf.MoveTowardsAngle(_yaw, camYaw, 180f * Time.deltaTime);

            var head = cam.transform.position;
            var rot = Quaternion.Euler(0, _yaw, 0);
            var pos = head - rot * Vector3.forward * 0.12f;
            float floor = transform.position.y;
            if (Physics.Raycast(pos + Vector3.up * 0.1f, Vector3.down, out var hit, head.y - floor + 0.6f, ~0, QueryTriggerInteraction.Ignore))
                floor = hit.point.y;
            _feet.SetPositionAndRotation(new Vector3(pos.x, floor, pos.z), rot);
        }
    }
}
