using System;
using System.Collections;
using UnityEngine;

namespace NewHeights
{
    [RequireComponent(typeof(MeshRenderer))]
    public class ScreenFader : MonoBehaviour
    {
        public static ScreenFader Instance { get; private set; }

        public float fadeInDuration = 0.8f;
        public float fadeOutDuration = 0.5f;

        MeshRenderer _renderer;
        Material _mat;
        float _alpha = 1f;

        void Awake()
        {
            Instance = this;
            _renderer = GetComponent<MeshRenderer>();
            _mat = _renderer.material;
            SetAlpha(1f);
        }

        void Start() => FadeIn();

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void FadeOut(Action done) { StopAllCoroutines(); StartCoroutine(Fade(1f, fadeOutDuration, done)); }
        public void FadeIn(Action done = null) { StopAllCoroutines(); StartCoroutine(Fade(0f, fadeInDuration, done)); }

        IEnumerator Fade(float target, float duration, Action done)
        {
            float start = _alpha;
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                SetAlpha(Mathf.Lerp(start, target, t / duration));
                yield return null;
            }
            SetAlpha(target);
            done?.Invoke();
        }

        void SetAlpha(float a)
        {
            _alpha = a;
            var c = Color.black;
            c.a = a;
            _mat.color = c;
            _renderer.enabled = a > 0.001f;
        }
    }
}
