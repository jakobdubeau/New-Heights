using UnityEngine;

namespace NewHeights
{
    public class Footsteps : MonoBehaviour
    {
        public AudioClip[] wood, stone, leaves, gravel;
        public float volume = 0.3f;
        public LayerMask groundMask = ~0;

        float _last;

        public void PlayAt(Vector3 foot, float loudness)
        {
            if (Time.timeSinceLevelLoad < 0.6f || Time.time - _last < 0.12f) return;
            if (!TryGround(foot + Vector3.up * 0.4f, out var hit)) return;
            var clips = ClipsFor(hit.collider);
            if (clips == null || clips.Length == 0) return;
            _last = Time.time;
            ProceduralAudio.PlayAt(clips[Random.Range(0, clips.Length)], hit.point, volume * loudness * Random.Range(0.8f, 1f), Random.Range(0.92f, 1.08f));
        }

        bool TryGround(Vector3 from, out RaycastHit best)
        {
            best = default;
            float bestDist = float.MaxValue;
            foreach (var h in Physics.RaycastAll(from, Vector3.down, 1.2f, groundMask, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (h.collider.attachedRigidbody && !h.collider.attachedRigidbody.isKinematic) continue;
                if (h.distance < bestDist)
                {
                    bestDist = h.distance;
                    best = h;
                }
            }
            return bestDist < float.MaxValue;
        }

        AudioClip[] ClipsFor(Collider c)
        {
            var r = c.GetComponent<Renderer>();
            string n = ((r && r.sharedMaterial ? r.sharedMaterial.name : "") + " " + c.name).ToLowerInvariant();
            if (n.Contains("plank") || n.Contains("wood") || n.Contains("walkway") || n.Contains("bridge") || n.Contains("table")) return wood;
            if (n.Contains("grass") || n.Contains("leaves") || n.Contains("soil")) return leaves;
            if (n.Contains("gravel") || n.Contains("rock")) return gravel;
            return stone;
        }
    }
}
