using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace NewHeights
{
    public class IgnoreHeldCollisions : MonoBehaviour
    {
        void Start()
        {
            var body = GetComponent<CharacterController>();
            if (!body) return;
            foreach (var grab in FindObjectsByType<XRGrabInteractable>(FindObjectsInactive.Include))
                foreach (var c in grab.GetComponentsInChildren<Collider>(true))
                    Physics.IgnoreCollision(body, c);
        }
    }
}
