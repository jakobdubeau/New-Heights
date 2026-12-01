using Unity.XR.CoreUtils;
using UnityEngine;

namespace NewHeights
{
    [RequireComponent(typeof(XROrigin))]
    public class EdgeSafety : MonoBehaviour
    {
        public Transform respawnPoint;
        public float probeRadius = 0.45f;
        public float probeDistance = 2.4f;
        public float graceSeconds = 0.75f;
        public LayerMask groundMask = ~0;

        XROrigin _origin;
        float _unsupported;
        bool _resetting;

        void Awake() => _origin = GetComponent<XROrigin>();

        void Update()
        {
            if (_resetting || !_origin.Camera) return;
            var head = _origin.Camera.transform.position;
            bool supported = Physics.SphereCast(head, probeRadius, Vector3.down, out _, probeDistance, groundMask, QueryTriggerInteraction.Ignore);
            _unsupported = supported ? 0f : _unsupported + Time.deltaTime;
            if (_unsupported > graceSeconds) BeginRespawn();
        }

        void BeginRespawn()
        {
            _resetting = true;
            if (ScreenFader.Instance) ScreenFader.Instance.FadeOut(Respawn);
            else Respawn();
        }

        void Respawn()
        {
            var p = respawnPoint ? respawnPoint.position : Vector3.zero;
            _origin.MoveCameraToWorldLocation(new Vector3(p.x, p.y + _origin.CameraInOriginSpaceHeight, p.z));
            _unsupported = 0f;
            _resetting = false;
            if (ScreenFader.Instance) ScreenFader.Instance.FadeIn();
        }
    }
}
