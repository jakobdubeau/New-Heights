using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace NewHeights
{
    public enum GoalKind { SocketFilled, Collected, Pressed, Gaze }

    public class TaskGoal : MonoBehaviour
    {
        public GoalKind kind;
        public string label;
        public int order;
        public Transform gazeTarget;
        public float gazeSeconds = 5f;
        public float gazeAngle = 22f;

        public bool IsDone { get; private set; }
        public float GazeTime { get; private set; }
        public event Action<TaskGoal> Completed;

        Transform _marker;
        Vector3 _markerScale;

        void Start()
        {
            _marker = transform.Find("Marker");
            if (_marker) _markerScale = _marker.localScale;
            switch (kind)
            {
                case GoalKind.SocketFilled:
                    GetComponent<XRSocketInteractor>().selectEntered.AddListener(_ => Complete());
                    break;
                case GoalKind.Collected:
                    GetComponent<XRGrabInteractable>().selectEntered.AddListener(_ => Complete());
                    break;
                case GoalKind.Pressed:
                    GetComponent<XRSimpleInteractable>().selectEntered.AddListener(_ => Complete());
                    break;
            }
        }

        void Update()
        {
            if (_marker && !IsDone)
            {
                float pulse = 1f + 0.12f * Mathf.Sin(Time.time * 3.5f);
                _marker.localScale = new Vector3(_markerScale.x * pulse, _markerScale.y, _markerScale.z * pulse);
            }
            if (kind != GoalKind.Gaze || IsDone || !gazeTarget) return;
            var cam = Camera.main;
            if (!cam) return;
            var fwd = cam.transform.forward;
            var to = gazeTarget.position - cam.transform.position;
            if (fwd.y < -0.35f && Vector3.Angle(fwd, to) < gazeAngle)
            {
                GazeTime += Time.deltaTime;
                if (GazeTime >= gazeSeconds) Complete();
            }
        }

        public void Complete()
        {
            if (IsDone) return;
            IsDone = true;
            GazeTime = gazeSeconds;
            if (_marker) _marker.gameObject.SetActive(false);
            ProceduralAudio.PlayAt(kind == GoalKind.Collected ? ProceduralAudio.Pop : ProceduralAudio.Chime,
                kind == GoalKind.Gaze && Camera.main ? Camera.main.transform.position : transform.position, 0.5f);
            Completed?.Invoke(this);
            if (kind == GoalKind.Collected) StartCoroutine(Vanish());
        }

        IEnumerator Vanish()
        {
            var grab = GetComponent<XRGrabInteractable>();
            yield return new WaitForSeconds(0.25f);
            if (grab && grab.isSelected && grab.interactionManager)
                grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
            Vector3 s = transform.localScale;
            for (float t = 0; t < 0.3f; t += Time.deltaTime)
            {
                transform.localScale = s * (1 - t / 0.3f);
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
