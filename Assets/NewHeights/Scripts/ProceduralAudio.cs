using UnityEngine;

namespace NewHeights
{
    public static class ProceduralAudio
    {
        const int Rate = 44100;
        static AudioClip _wind, _chime, _bell, _pop, _creak, _knock;

        public static AudioClip Wind => _wind ? _wind : _wind = MakeWind();
        public static AudioClip Chime => _chime ? _chime : _chime = MakeTones("Chime", new[] { 880f, 1318.5f, 1760f }, 1.6f, 3.5f, 0.08f);
        public static AudioClip Bell => _bell ? _bell : _bell = MakeTones("Bell", new[] { 523.3f, 1046.5f, 1569.8f, 2637f }, 3.0f, 1.6f, 0f);
        public static AudioClip Pop => _pop ? _pop : _pop = MakeTones("Pop", new[] { 660f, 990f }, 0.35f, 9f, 0f);
        public static AudioClip Creak => _creak ? _creak : _creak = MakeCreak();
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

        static AudioClip MakeWind()
        {
            int n = Rate * 8;
            var data = new float[n];
            var rng = new System.Random(7);
            float lp1 = 0, lp2 = 0;
            for (int i = 0; i < n; i++)
            {
                float white = (float)(rng.NextDouble() * 2 - 1);
                float t = (float)i / n;
                float gust = 0.55f + 0.30f * Mathf.Sin(t * Mathf.PI * 2 * 2) + 0.15f * Mathf.Sin(t * Mathf.PI * 2 * 5 + 1.3f);
                float cutoff = 0.015f + 0.03f * gust;
                lp1 += cutoff * (white - lp1);
                lp2 += cutoff * (lp1 - lp2);
                data[i] = lp2 * gust * 6f;
            }
            int fade = Rate / 4;
            for (int i = 0; i < fade; i++)
            {
                float a = (float)i / fade;
                data[i] = data[i] * a + data[n - fade + i] * (1 - a);
            }
            var clip = AudioClip.Create("Wind", n - fade, 1, Rate, false);
            var trimmed = new float[n - fade];
            System.Array.Copy(data, trimmed, n - fade);
            clip.SetData(trimmed, 0);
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

        static AudioClip MakeCreak()
        {
            int n = (int)(Rate * 0.6f);
            var data = new float[n];
            var rng = new System.Random(3);
            float phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float freq = 90 + 40 * Mathf.Sin(t * 9) + (float)rng.NextDouble() * 30;
                phase += freq / Rate;
                float saw = (phase % 1f) * 2 - 1;
                float env = Mathf.Sin(Mathf.PI * t / 0.6f);
                data[i] = saw * env * 0.25f * (0.6f + 0.4f * (float)rng.NextDouble());
            }
            var clip = AudioClip.Create("Creak", n, 1, Rate, false);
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
