using UnityEngine;

namespace NewHeights
{
    public class SimulatorHandFollow : MonoBehaviour
    {
        public Vector3 offset;

        void Update()
        {
            var cam = Camera.main;
            if (!cam || !transform.parent) return;
            var localForward = transform.parent.InverseTransformDirection(cam.transform.forward);
            localForward.y = 0;
            if (localForward.sqrMagnitude < 1e-4f) return;
            transform.localPosition = Quaternion.LookRotation(localForward.normalized, Vector3.up) * offset;
        }
    }
}
