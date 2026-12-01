using UnityEngine;

namespace NewHeights
{
    public class AmbientSound : MonoBehaviour
    {
        public AudioClip clip;
        public float volume = 0.3f;
        public float heightVolume;
        public float spatial;
        public float minDistance = 5f;
        public float maxDistance = 200f;

        void Start()
        {
            if (!clip) return;
            var rig = FindAnyObjectByType<ExposureRig>();
            float k = rig ? Mathf.Clamp01(rig.Height / 250f) : 0f;
            var src = gameObject.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.volume = volume + heightVolume * k;
            src.spatialBlend = spatial;
            src.minDistance = minDistance;
            src.maxDistance = maxDistance;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.time = Random.Range(0f, clip.length * 0.9f);
            src.Play();
        }
    }
}
