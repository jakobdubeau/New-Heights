using UnityEngine;

namespace NewHeights
{
    public class FallReset : MonoBehaviour
    {
        public float resetBelow = -4f;

        Vector3 _pos;
        Quaternion _rot;
        Rigidbody _rb;

        void Awake()
        {
            _pos = transform.position;
            _rot = transform.rotation;
            _rb = GetComponent<Rigidbody>();
        }

        void Update()
        {
            if (transform.position.y > resetBelow) return;
            if (_rb && !_rb.isKinematic)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
            transform.SetPositionAndRotation(_pos, _rot);
            ProceduralAudio.PlayAt(ProceduralAudio.Pop, _pos, 0.3f);
        }
    }
}
