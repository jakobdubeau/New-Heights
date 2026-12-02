using UnityEngine;

namespace NewHeights
{
    public class SimulatorHandFollow : MonoBehaviour
    {
        public Vector3 offset;
        public float followSharpness = 9f;
        public float swing = 0.04f;
        public float bob = 0.012f;
        public float breathe = 0.005f;

        float _yaw, _speed, _phase;
        Vector3 _lastCam;
        bool _init;

        void Update()
        {
            var cam = Camera.main;
            if (!cam || !transform.parent) return;
            float dt = Time.deltaTime;

            var localForward = transform.parent.InverseTransformDirection(cam.transform.forward);
            localForward.y = 0;
            if (localForward.sqrMagnitude < 1e-4f) return;
            float targetYaw = Mathf.Atan2(localForward.x, localForward.z) * Mathf.Rad2Deg;

            var camPos = cam.transform.position;
            if (!_init)
            {
                _yaw = targetYaw;
                _lastCam = camPos;
                _init = true;
            }

            _yaw = Mathf.LerpAngle(_yaw, targetYaw, 1f - Mathf.Exp(-followSharpness * dt));

            var moved = camPos - _lastCam;
            moved.y = 0;
            _lastCam = camPos;
            float speed = dt > 0f ? moved.magnitude / dt : 0f;
            if (speed > 6f) speed = 0f;
            _speed = Mathf.Lerp(_speed, Mathf.Clamp01(speed / 1.4f), 1f - Mathf.Exp(-6f * dt));
            _phase += dt * Mathf.PI * 2f * 1.45f * _speed;

            float side = Mathf.Sign(offset.x);
            float walkSwing = Mathf.Sin(_phase + (side > 0 ? Mathf.PI : 0f)) * swing * _speed;
            float walkBob = Mathf.Abs(Mathf.Sin(_phase)) * bob * _speed;
            float rest = Mathf.Sin(Time.time * 1.25f + side * 0.6f) * breathe * (1f - _speed);

            var rot = Quaternion.Euler(0, _yaw, 0);
            transform.localRotation = rot;
            transform.localPosition = rot * (offset + new Vector3(0f, rest - walkBob, walkSwing));
        }
    }
}
