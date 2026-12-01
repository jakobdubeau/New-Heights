using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace NewHeights
{
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class Bell : MonoBehaviour
    {
        public Transform swingPivot;

        void Start() => GetComponent<XRSimpleInteractable>().selectEntered.AddListener(_ => Ring());

        public void Ring()
        {
            ProceduralAudio.PlayAt(ProceduralAudio.Bell, transform.position, 0.6f);
            if (swingPivot) { StopAllCoroutines(); StartCoroutine(Swing()); }
        }

        IEnumerator Swing()
        {
            var rest = swingPivot.localRotation;
            for (float t = 0; t < 2.5f; t += Time.deltaTime)
            {
                float angle = 25f * Mathf.Exp(-1.6f * t) * Mathf.Sin(t * 9f);
                swingPivot.localRotation = rest * Quaternion.Euler(angle, 0, 0);
                yield return null;
            }
            swingPivot.localRotation = rest;
        }
    }
}
