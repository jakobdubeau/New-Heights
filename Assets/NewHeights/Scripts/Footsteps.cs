using UnityEngine;

namespace NewHeights
{
    public class Footsteps : MonoBehaviour
    {
        public AudioClip[] wood, stone, leaves, gravel;
        public float stride = 0.62f;
        public float volume = 0.35f;
        public LayerMask groundMask = ~0;

        Vector3 _last;
        float _travel;
        bool _init;
        int _side;

        void LateUpdate()
        {
            var cam = Camera.main;
            if (!cam) return;
            var head = cam.transform.position;
            var flat = new Vector3(head.x, 0, head.z);
            if (!_init)
            {
                _last = flat;
                _init = true;
                return;
            }

            float moved = Vector3.Distance(flat, _last);
            _last = flat;
            if (moved > 0.9f)
            {
                Step(head, 1.1f);
                _travel = 0;
                return;
            }
            _travel += moved;
            if (_travel < stride) return;
            _travel = 0;
            Step(head, 1f);
        }

        void Step(Vector3 head, float loudness)
        {
            if (!TryGround(head, out var hit)) return;
            var clips = ClipsFor(hit.collider);
            if (clips == null || clips.Length == 0) return;
            var right = Camera.main.transform.right;
            right.y = 0;
            _side = 1 - _side;
            var pos = hit.point + right.normalized * (_side == 0 ? -0.1f : 0.1f);
            ProceduralAudio.PlayAt(clips[Random.Range(0, clips.Length)], pos, volume * loudness * Random.Range(0.85f, 1f), Random.Range(0.92f, 1.08f));
        }

        bool TryGround(Vector3 from, out RaycastHit best)
        {
            best = default;
            float bestDist = float.MaxValue;
            foreach (var h in Physics.RaycastAll(from, Vector3.down, 3f, groundMask, QueryTriggerInteraction.Ignore))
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
