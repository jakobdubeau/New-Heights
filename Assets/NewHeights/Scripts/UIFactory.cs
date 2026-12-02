using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace NewHeights
{
    public static class UIFactory
    {
        public static readonly Color PanelColor = new Color(0.07f, 0.09f, 0.12f, 0.9f);
        public static readonly Color ButtonColor = new Color(0.18f, 0.22f, 0.28f, 1f);
        public static readonly Color SelectedColor = new Color(0.22f, 0.6f, 0.52f, 1f);
        public static readonly Color DangerColor = new Color(0.72f, 0.33f, 0.3f, 1f);
        public static readonly Color TextColor = new Color(0.95f, 0.96f, 0.97f, 1f);
        public static readonly Color MutedColor = new Color(0.64f, 0.7f, 0.77f, 1f);
        public static readonly Color AccentColor = new Color(0.45f, 0.86f, 0.74f, 1f);
        public const string MutedHex = "#A3B0BD";
        public const string AccentHex = "#73DBBD";

        static Sprite _rounded;

        public static Sprite Rounded
        {
            get
            {
                if (_rounded) return _rounded;
                const int size = 64, radius = 24;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                    float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(radius - d + 0.5f)));
                }
                tex.Apply();
                _rounded = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
                return _rounded;
            }
        }

        static void Round(Image img, float corner = 1f)
        {
            img.sprite = Rounded;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f / Mathf.Max(0.1f, corner);
        }

        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem));
            es.AddComponent<XRUIInputModule>();
        }

        public static RectTransform Panel(string name, Transform parent, Vector3 worldPos, Quaternion worldRot, Vector2 sizePx, bool interactive = true)
        {
            EnsureEventSystem();
            var go = new GameObject(name, typeof(RectTransform));
            if (parent) go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = Camera.main;
            go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 3;
            if (interactive)
            {
                go.AddComponent<TrackedDeviceGraphicRaycaster>();
                go.AddComponent<GraphicRaycaster>();
            }

            var rt = (RectTransform)go.transform;
            rt.sizeDelta = sizePx;
            rt.position = worldPos;
            rt.rotation = worldRot;
            rt.localScale = Vector3.one * 0.001f;

            var bg = go.AddComponent<Image>();
            bg.color = PanelColor;
            Round(bg, 1.6f);
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.06f);
            outline.effectDistance = new Vector2(3, -3);

            var layout = go.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(48, 48, 40, 44);
            layout.spacing = 16;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            go.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return rt;
        }

        public static TMP_Text Label(Transform parent, string text, float fontSize = 40, FontStyles style = FontStyles.Normal, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.alignment = align;
            t.color = TextColor;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.lineSpacing = 4;
            return t;
        }

        public static TMP_Text Title(Transform parent, string text, float fontSize = 64)
        {
            var t = Label(parent, text, fontSize, FontStyles.Bold);
            t.characterSpacing = 2;
            return t;
        }

        public static TMP_Text Section(Transform parent, string text)
        {
            var t = Label(parent, text.ToUpperInvariant(), 24, FontStyles.Bold, TextAlignmentOptions.Left);
            t.color = MutedColor;
            t.characterSpacing = 8;
            t.margin = new Vector4(4, 10, 0, 0);
            return t;
        }

        public static TMP_Text Muted(Transform parent, string text, float fontSize = 26, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var t = Label(parent, text, fontSize, FontStyles.Normal, align);
            t.color = MutedColor;
            return t;
        }

        public static void Divider(Transform parent)
        {
            var go = new GameObject("Divider", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0.1f);
            go.AddComponent<LayoutElement>().preferredHeight = 2;
        }

        public static RectTransform Row(Transform parent, float height, float spacing = 14)
        {
            var go = new GameObject("Row", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var h = go.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;
            go.AddComponent<LayoutElement>().preferredHeight = height;
            return (RectTransform)go.transform;
        }

        public static Button Button(Transform parent, string text, Action onClick, float fontSize = 36, Color? color = null, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var go = new GameObject("Button: " + text, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color ?? ButtonColor;
            Round(img);
            var b = go.AddComponent<Button>();
            var colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.22f, 1.22f, 1.22f, 1f);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            b.colors = colors;
            b.onClick.AddListener(() =>
            {
                UISounds.Click();
                onClick?.Invoke();
            });
            var trigger = go.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => UISounds.Hover());
            trigger.triggers.Add(enter);

            var label = Label(go.transform, text, fontSize, FontStyles.Bold, align);
            var lrt = label.rectTransform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(align == TextAlignmentOptions.Center ? 10 : 28, 4);
            lrt.offsetMax = new Vector2(align == TextAlignmentOptions.Center ? -10 : -28, -4);
            return b;
        }

        public static void SetButtonColor(Button b, Color c) => b.GetComponent<Image>().color = c;

        public static void SetButtonText(Button b, string text) => b.GetComponentInChildren<TMP_Text>().text = text;

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }
    }
}
