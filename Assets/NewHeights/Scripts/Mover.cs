using UnityEngine;

namespace NewHeights
{
    public class Mover : MonoBehaviour
    {
        public Vector3 velocity = new Vector3(8, 0, 0);
        public float range = 80f;

        Vector3 _start;

        void Start()
        {
            _start = transform.localPosition;
            if (velocity.sqrMagnitude > 0) transform.localRotation = Quaternion.LookRotation(velocity.normalized, Vector3.up) * Quaternion.Euler(0, 90, 0);
        }

        void Update()
        {
            transform.localPosition += velocity * Time.deltaTime;
            var dir = velocity.normalized;
            float along = Vector3.Dot(transform.localPosition - _start, dir);
            if (along > range) transform.localPosition -= dir * range * 2f;
        }
    }
}
