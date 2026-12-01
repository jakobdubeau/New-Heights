using UnityEngine;

namespace NewHeights
{
    [RequireComponent(typeof(Rigidbody))]
    public class ImpactSound : MonoBehaviour
    {
        public float pitch = 1f;
        public float minSpeed = 0.8f;

        float _last;

        void OnCollisionEnter(Collision c)
        {
            float v = c.relativeVelocity.magnitude;
            if (v < minSpeed || Time.time - _last < 0.3f || Time.timeSinceLevelLoad < 1.5f) return;
            _last = Time.time;
            var point = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
            ProceduralAudio.PlayAt(ProceduralAudio.Knock, point, Mathf.Clamp01(v / 4f) * 0.55f, pitch * Random.Range(0.9f, 1.1f));
        }
    }
}
