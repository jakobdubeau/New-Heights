using UnityEngine;

namespace NewHeights
{
    public class UISounds : MonoBehaviour
    {
        public AudioClip click, hover, goal, complete, reset, bell;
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

        public static void Goal(Vector3 at) => At(_instance ? _instance.goal : null, ProceduralAudio.Chime, at, 0.45f, 1f);
        public static void Complete() => Play(_instance && _instance.complete ? _instance.complete : ProceduralAudio.Chime, 0.5f);
        public static void Reset(Vector3 at) => At(_instance ? _instance.reset : null, ProceduralAudio.Pop, at, 0.35f, 1f);
        public static void Bell(Vector3 at) => At(_instance ? _instance.bell : null, ProceduralAudio.Bell, at, 0.75f, 0.72f);

        static void At(AudioClip clip, AudioClip fallback, Vector3 at, float volume, float pitch)
        {
            ProceduralAudio.PlayAt(clip ? clip : fallback, at, volume, clip ? pitch : 1f);
        }

        public static void Grab(Vector3 at) => Hand(at, 0.35f, 1f);

        public static void Release(Vector3 at) => Hand(at, 0.18f, 1.15f);

        static void Hand(Vector3 at, float volume, float pitch)
        {
            if (!_instance || _instance.grabs == null || _instance.grabs.Length == 0) return;
            var clip = _instance.grabs[Random.Range(0, _instance.grabs.Length)];
            ProceduralAudio.PlayAt(clip, at, volume * AudioGain.For(clip, 0.4f), pitch * Random.Range(0.94f, 1.06f));
        }

        static void Play(AudioClip clip, float volume)
        {
            if (_instance && clip) _instance._source.PlayOneShot(clip, volume);
        }
    }
}
