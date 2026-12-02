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
        public static readonly Color PanelColor = new Color(0.08f, 0.11f, 0.16f, 0.92f);
        public static readonly Color ButtonColor = new Color(0.22f, 0.36f, 0.55f, 1f);
        public static readonly Color SelectedColor = new Color(0.20f, 0.62f, 0.38f, 1f);
        public static readonly Color DangerColor = new Color(0.65f, 0.25f, 0.22f, 1f);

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

            var layout = go.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(40, 40, 36, 36);
            layout.spacing = 18;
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
            t.color = Color.white;
            t.textWrappingMode = TextWrappingModes.Normal;
            return t;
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

        public static Button Button(Transform parent, string text, Action onClick, float fontSize = 38, Color? color = null)
        {
            var go = new GameObject("Button: " + text, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color ?? ButtonColor;
            var b = go.AddComponent<Button>();
            var colors = b.colors;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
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

            var label = Label(go.transform, text, fontSize, FontStyles.Bold);
            var lrt = label.rectTransform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(10, 4);
            lrt.offsetMax = new Vector2(-10, -4);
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
