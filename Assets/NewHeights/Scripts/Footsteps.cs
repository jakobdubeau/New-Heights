using UnityEngine;

namespace NewHeights
{
    public enum Surface { Concrete, Wood, Grass, Gravel, Metal }

    public class Footsteps : MonoBehaviour
    {
        public AudioClip[] concrete, wood, grass, gravel, metalRing;
        public float volume = 0.3f;
        public LayerMask groundMask = ~0;

        float _last;
        int _lastIndex = -1;

        public void PlayAt(Vector3 foot, float loudness)
        {
            if (Time.timeSinceLevelLoad < 0.6f || Time.time - _last < 0.12f) return;
            if (!TryGround(foot + Vector3.up * 0.4f, out var hit)) return;
            var surface = SurfaceOf(hit.collider);
            var clips = surface switch
            {
                Surface.Wood => wood,
                Surface.Grass => grass,
                Surface.Gravel => gravel,
                _ => concrete,
            };
            if (clips == null || clips.Length == 0) return;
            _last = Time.time;
            var clip = Pick(clips);
            ProceduralAudio.PlayAt(clip, hit.point, volume * loudness * AudioGain.For(clip, 0.3f) * Random.Range(0.85f, 1f), Random.Range(0.93f, 1.07f));
            if (surface == Surface.Metal && metalRing != null && metalRing.Length > 0)
            {
                var ring = metalRing[Random.Range(0, metalRing.Length)];
                ProceduralAudio.PlayAt(ring, hit.point, volume * loudness * AudioGain.For(ring, 0.3f) * 0.2f, Random.Range(0.55f, 0.65f));
            }
        }

        AudioClip Pick(AudioClip[] clips)
        {
            int i = Random.Range(0, clips.Length);
            if (clips.Length > 1 && i == _lastIndex) i = (i + 1) % clips.Length;
            _lastIndex = i;
            return clips[i];
        }

        bool TryGround(Vector3 from, out RaycastHit best)
        {
            best = default;
            float bestDist = float.MaxValue, bestVisible = float.MaxValue;
            RaycastHit visible = default;
            foreach (var h in Physics.RaycastAll(from, Vector3.down, 1.2f, groundMask, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (h.collider.attachedRigidbody && !h.collider.attachedRigidbody.isKinematic) continue;
                if (h.distance < bestDist)
                {
                    bestDist = h.distance;
                    best = h;
                }
                if (h.collider.GetComponent<Renderer>() && h.distance < bestVisible)
                {
                    bestVisible = h.distance;
                    visible = h;
                }
            }
            if (bestVisible < bestDist + 0.25f) best = visible;
            return bestDist < float.MaxValue;
        }

        public static Surface SurfaceOf(Collider c)
        {
            var r = c.GetComponent<Renderer>();
            string n = ((r && r.sharedMaterial ? r.sharedMaterial.name : "") + " " + c.name).ToLowerInvariant();
            if (n.Contains("steel") || n.Contains("metal") || n.Contains("beam")) return Surface.Metal;
            if (n.Contains("plank") || n.Contains("wood") || n.Contains("walkway") || n.Contains("table") || n.Contains("bench") || n.Contains("crate")) return Surface.Wood;
            if (n.Contains("grass") || n.Contains("leaves") || n.Contains("soil")) return Surface.Grass;
            if (n.Contains("gravel") || n.Contains("rock") || n.Contains("dirt")) return Surface.Gravel;
            return Surface.Concrete;
        }
    }
}
