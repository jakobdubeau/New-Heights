using UnityEngine;

namespace NewHeights
{
    public class Bird : MonoBehaviour
    {
        public Vector3 center;
        public float depthFraction = 0.5f;
        public float radius = 25f;
        public float speed = 7f;
        public Transform wingL, wingR, outerL, outerR;

        float _angle, _offset, _y;

        void Start()
        {
            _angle = Random.value * Mathf.PI * 2f;
            _offset = Random.value * 10f;
            var rig = FindAnyObjectByType<ExposureRig>();
            _y = rig ? -rig.Height * depthFraction : center.y;
            if (Random.value > 0.5f) speed = -speed;
        }

        void Update()
        {
            _angle += speed / radius * Time.deltaTime;
            var p = center + new Vector3(Mathf.Cos(_angle) * radius, 0, Mathf.Sin(_angle) * radius);
            p.y = _y + Mathf.Sin(_angle * 3f) * 1.5f;
            var tangent = new Vector3(-Mathf.Sin(_angle), 0, Mathf.Cos(_angle)) * Mathf.Sign(speed);
            float bank = 16f * Mathf.Sign(speed);
            transform.SetPositionAndRotation(p, Quaternion.LookRotation(tangent, Vector3.up) * Quaternion.Euler(0, 0, bank));

            float t = Time.time + _offset;
            float cycle = t % 4.6f;
            float flapping = Mathf.Clamp01(Mathf.Min(cycle, 1.7f - cycle) * 5f);
            float beat = Mathf.Sin(t * 11f);
            float inner = beat * 34f * flapping + 7f * (1f - flapping);
            float outer = Mathf.Sin(t * 11f - 0.7f) * 22f * flapping - 5f * (1f - flapping);
            if (wingL) wingL.localRotation = Quaternion.Euler(0, 0, inner);
            if (wingR) wingR.localRotation = Quaternion.Euler(0, 0, -inner);
            if (outerL) outerL.localRotation = Quaternion.Euler(0, 0, outer);
            if (outerR) outerR.localRotation = Quaternion.Euler(0, 0, -outer);
        }
    }
}
