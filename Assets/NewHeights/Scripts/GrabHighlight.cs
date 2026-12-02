using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace NewHeights
{
    [RequireComponent(typeof(XRBaseInteractable))]
    public class GrabHighlight : MonoBehaviour
    {
        public float brighten = 1.35f;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        readonly List<(Renderer r, int index, Color color)> _slots = new List<(Renderer, int, Color)>();
        MaterialPropertyBlock _block;
        XRBaseInteractable _interactable;
        bool _lit;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _interactable = GetComponent<XRBaseInteractable>();
            _interactable.selectEntered.AddListener(e =>
            {
                if (!(e.interactorObject is UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor)) UISounds.Grab(transform.position);
            });
            _interactable.selectExited.AddListener(e =>
            {
                if (!(e.interactorObject is UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor) && !e.isCanceled) UISounds.Release(transform.position);
            });
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] && mats[i].HasProperty(BaseColor)) _slots.Add((r, i, mats[i].GetColor(BaseColor)));
            }
        }

        void Update()
        {
            bool lit = _interactable.isHovered && !_interactable.isSelected;
            if (lit == _lit) return;
            _lit = lit;
            foreach (var (r, index, color) in _slots)
            {
                r.GetPropertyBlock(_block, index);
                _block.SetColor(BaseColor, lit ? color * brighten : color);
                r.SetPropertyBlock(_block, index);
            }
        }
    }
}
