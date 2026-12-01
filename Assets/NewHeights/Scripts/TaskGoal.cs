using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace NewHeights
{
    public enum GoalKind { SocketFilled, Collected, Pressed }

    public class TaskGoal : MonoBehaviour
    {
        public GoalKind kind;

        public bool IsDone { get; private set; }
        public event Action<TaskGoal> Completed;

        void Start()
        {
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

        public void Complete()
        {
            if (IsDone) return;
            IsDone = true;
            ProceduralAudio.PlayAt(kind == GoalKind.Collected ? ProceduralAudio.Pop : ProceduralAudio.Chime, transform.position, 0.5f);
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
