using UnityEngine;

namespace NewHeights
{
    public static class ProceduralAudio
    {
        const int Rate = 44100;
        static AudioClip _chime, _bell, _pop, _knock;

        public static AudioClip Chime => _chime ? _chime : _chime = MakeTones("Chime", new[] { 880f, 1318.5f, 1760f }, 1.6f, 3.5f, 0.08f);
        public static AudioClip Bell => _bell ? _bell : _bell = MakeTones("Bell", new[] { 523.3f, 1046.5f, 1569.8f, 2637f }, 3.0f, 1.6f, 0f);
        public static AudioClip Pop => _pop ? _pop : _pop = MakeTones("Pop", new[] { 660f, 990f }, 0.35f, 9f, 0f);
        public static AudioClip Knock => _knock ? _knock : _knock = MakeKnock();

        static AudioClip MakeKnock()
        {
            int n = (int)(Rate * 0.18f);
            var data = new float[n];
            var rng = new System.Random(11);
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float noise = (float)(rng.NextDouble() * 2 - 1);
                lp += 0.25f * (noise - lp);
                data[i] = (0.6f * Mathf.Sin(2 * Mathf.PI * 180f * t) * Mathf.Exp(-30f * t) + 0.5f * lp * Mathf.Exp(-60f * t)) * Mathf.Min(1, t * 2000);
            }
            var clip = AudioClip.Create("Knock", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip MakeTones(string name, float[] freqs, float seconds, float decay, float arpeggio)
        {
            int n = (int)(Rate * seconds);
            var data = new float[n];
            for (int f = 0; f < freqs.Length; f++)
            {
                int start = (int)(f * arpeggio * Rate);
                float amp = 0.5f / (1 + f * 0.6f);
                for (int i = start; i < n; i++)
                {
                    float t = (float)(i - start) / Rate;
                    data[i] += amp * Mathf.Sin(2 * Mathf.PI * freqs[f] * t) * Mathf.Exp(-decay * t) * Mathf.Min(1, t * 200);
                }
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static void PlayAt(AudioClip clip, Vector3 pos, float volume = 1f, float pitch = 1f)
        {
            var go = new GameObject("OneShot " + clip.name);
            go.transform.position = pos;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.volume = volume;
            src.pitch = pitch;
            src.spatialBlend = 1f;
            src.minDistance = 1.5f;
            src.Play();
            Object.Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
        }
    }
}
