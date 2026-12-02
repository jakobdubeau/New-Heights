using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace NewHeights
{
    [RequireComponent(typeof(XROrigin))]
    public class SpawnAlign : MonoBehaviour
    {
        Vector3 _spawn;
        float _yaw;

        void Awake()
        {
            _spawn = transform.position;
            _yaw = transform.eulerAngles.y;
        }

        IEnumerator Start()
        {
            for (int i = 0; i < 3; i++) yield return null;
            Recenter();
        }

        public void Recenter()
        {
            var origin = GetComponent<XROrigin>();
            if (!origin.Camera) return;
            origin.MatchOriginUpCameraForward(Vector3.up, Quaternion.Euler(0, _yaw, 0) * Vector3.forward);
            origin.MoveCameraToWorldLocation(new Vector3(_spawn.x, _spawn.y + origin.CameraInOriginSpaceHeight, _spawn.z));
        }
    }
}
