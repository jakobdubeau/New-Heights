using UnityEngine;

namespace NewHeights
{
    public class UISounds : MonoBehaviour
    {
        public AudioClip click, hover, grab;

        static UISounds _instance;
        AudioSource _source;

        void Awake()
        {
            _instance = this;
            _source = gameObject.AddComponent<AudioSource>();
            _source.spatialBlend = 0f;
            _source.playOnAwake = false;
        }

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        public static void Click() => Play(_instance ? _instance.click : null, 0.35f);
        public static void Hover() => Play(_instance ? _instance.hover : null, 0.12f);

        public static void Grab(Vector3 at)
        {
            if (_instance && _instance.grab) ProceduralAudio.PlayAt(_instance.grab, at, 0.18f, Random.Range(0.95f, 1.05f));
        }

        static void Play(AudioClip clip, float volume)
        {
            if (_instance && clip) _instance._source.PlayOneShot(clip, volume);
        }
    }
}
