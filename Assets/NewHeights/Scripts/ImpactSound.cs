using UnityEngine;

namespace NewHeights
{
    [RequireComponent(typeof(Rigidbody))]
    public class ImpactSound : MonoBehaviour
    {
        public AudioClip[] clips;
        public float pitch = 1f;
        public float volume = 0.5f;
        public float minSpeed = 0.8f;

        float _last;

        void OnCollisionEnter(Collision c)
        {
            float v = c.relativeVelocity.magnitude;
            if (v < minSpeed || Time.time - _last < 0.3f || Time.timeSinceLevelLoad < 1.5f) return;
            _last = Time.time;
            var point = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
            float loud = Mathf.Clamp01(v / 4f) * volume;
            var clip = clips != null && clips.Length > 0 ? clips[Random.Range(0, clips.Length)] : ProceduralAudio.Knock;
            ProceduralAudio.PlayAt(clip, point, loud * AudioGain.For(clip, 0.8f), pitch * Random.Range(0.92f, 1.08f));
        }
    }
}
