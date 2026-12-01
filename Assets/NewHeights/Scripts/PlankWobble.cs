using UnityEngine;

namespace NewHeights
{
    public class PlankWobble : MonoBehaviour
    {
        public Transform plankStart;
        public float length = 5f;
        public float halfWidth = 0.6f;
        public float maxAngle = 0.6f;
        public float creakInterval = 3.5f;

        Quaternion _rest;
        float _nextCreak;

        void Awake() => _rest = transform.localRotation;

        void Update()
        {
            var cam = Camera.main;
            if (!cam || !plankStart) return;

            var local = plankStart.InverseTransformPoint(cam.transform.position);
            bool onPlank = local.z > 0 && local.z < length && Mathf.Abs(local.x) < halfWidth;
            float along = onPlank ? local.z / length : 0f;

            float angle = maxAngle * along * Mathf.Sin(Time.time * 1.9f) + maxAngle * 0.5f * along;
            transform.localRotation = Quaternion.Slerp(transform.localRotation, _rest * Quaternion.Euler(angle, 0, 0), Time.deltaTime * 4f);

            if (onPlank && Time.time > _nextCreak)
            {
                _nextCreak = Time.time + creakInterval * Random.Range(0.7f, 1.3f);
                ProceduralAudio.PlayAt(ProceduralAudio.Creak, cam.transform.position + Vector3.down * 1.5f, 0.3f);
            }
        }
    }
}
