using UnityEngine;

namespace NewHeights
{
    public class Bird : MonoBehaviour
    {
        public Vector3 center;
        public float depthFraction = 0.5f;
        public float radius = 25f;
        public float speed = 7f;
        public Transform wingL, wingR;

        float _angle, _flapOffset, _y;

        void Start()
        {
            _angle = Random.value * Mathf.PI * 2f;
            _flapOffset = Random.value * 10f;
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
            transform.SetPositionAndRotation(p, Quaternion.LookRotation(tangent, Vector3.up));

            float flap = Mathf.Sin((Time.time + _flapOffset) * 9f) * 35f;
            if (wingL) wingL.localRotation = Quaternion.Euler(0, 0, flap);
            if (wingR) wingR.localRotation = Quaternion.Euler(0, 0, -flap);
        }
    }
}
