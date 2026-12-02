using System.Collections.Generic;
using UnityEngine;

namespace NewHeights
{
    public static class AudioGain
    {
        static readonly Dictionary<AudioClip, float> Peaks = new Dictionary<AudioClip, float>();

        public static float For(AudioClip clip, float targetPeak)
        {
            if (!clip) return 1f;
            if (!Peaks.TryGetValue(clip, out float peak))
            {
                peak = 0f;
                if (clip.loadState == AudioDataLoadState.Loaded || clip.LoadAudioData())
                {
                    var data = new float[clip.samples * clip.channels];
                    if (clip.GetData(data, 0))
                        foreach (var v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
                }
                if (peak <= 0.001f) return 1f;
                Peaks[clip] = peak;
            }
            return Mathf.Clamp(targetPeak / peak, 0.2f, 6f);
        }
    }
}
