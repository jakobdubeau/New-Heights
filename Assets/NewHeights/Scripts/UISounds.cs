using UnityEngine;

namespace NewHeights
{
    public class UISounds : MonoBehaviour
    {
        public AudioClip click, hover;
        public AudioClip[] grabs;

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

        public static void Grab(Vector3 at) => Hand(at, 0.35f, 1f);

        public static void Release(Vector3 at) => Hand(at, 0.18f, 1.15f);

        static void Hand(Vector3 at, float volume, float pitch)
        {
            if (!_instance || _instance.grabs == null || _instance.grabs.Length == 0) return;
            var clip = _instance.grabs[Random.Range(0, _instance.grabs.Length)];
            ProceduralAudio.PlayAt(clip, at, volume, pitch * Random.Range(0.94f, 1.06f));
        }

        static void Play(AudioClip clip, float volume)
        {
            if (_instance && clip) _instance._source.PlayOneShot(clip, volume);
        }
    }
}
