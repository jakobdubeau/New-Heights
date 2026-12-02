using UnityEngine;
using UnityEngine.Rendering;

namespace NewHeights
{
    public class CloudLayer : MonoBehaviour
    {
        public Material material;
        public float minHeight = 100f;
        public float depthFraction = 0.42f;
        public int count = 22;
        public float radius = 260f;
        public Vector3 drift = new Vector3(0.6f, 0f, 0.25f);

        Transform _layer;

        void Start()
        {
            var rig = FindAnyObjectByType<ExposureRig>();
            if (!material || !rig || rig.Height < minHeight) return;
            _layer = new GameObject("Clouds").transform;
            _layer.position = new Vector3(0, -rig.Height * depthFraction, 0);
            var rng = new System.Random(5);
            for (int i = 0; i < count; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(q.GetComponent<Collider>());
                q.name = "Cloud";
                q.transform.SetParent(_layer, false);
                float a = (float)rng.NextDouble() * Mathf.PI * 2, d = 25f + (float)rng.NextDouble() * radius;
                q.transform.localPosition = new Vector3(Mathf.Cos(a) * d, (float)rng.NextDouble() * 12f - 6f, Mathf.Sin(a) * d);
                q.transform.localRotation = Quaternion.Euler(90f, (float)rng.NextDouble() * 360f, 0f);
                float size = 45f + (float)rng.NextDouble() * 70f;
                q.transform.localScale = new Vector3(size, size * (0.55f + (float)rng.NextDouble() * 0.4f), 1f);
                var r = q.GetComponent<MeshRenderer>();
                r.sharedMaterial = material;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        void Update()
        {
            if (!_layer) return;
            _layer.position += drift * Time.deltaTime;
        }
    }
}
