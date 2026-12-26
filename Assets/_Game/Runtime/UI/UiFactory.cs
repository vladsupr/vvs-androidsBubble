using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace Game.Runtime.UI
{
    public static class UiTheme
    {
        public static readonly Color Text = Color.white;
        public static readonly Color MutedText = new Color(1f, 1f, 1f, 0.55f);
        public static readonly Color Highlight = new Color(1f, 0.82f, 0.3f);
        public static readonly Color PrimaryButton = new Color(0.27f, 0.62f, 1f);
        public static readonly Color SecondaryButton = new Color(0.2f, 0.22f, 0.3f);
        public static readonly Color PurchaseButton = new Color(0.93f, 0.5f, 0.14f);
        public static readonly Color Panel = new Color(0.09f, 0.12f, 0.23f); // opaque: the screen below must not show through
        public static readonly Color Warning = new Color(1f, 0.45f, 0.4f);
    }

    /// <summary>
    /// Builds uGUI elements from code (no prefabs needed for the sample).
    /// Anchors are fractions of the parent, so layouts scale to every phone and tablet.
    /// </summary>
    public static class UiFactory
    {
        // No static cache on purpose: Unity already caches built-in resources, and stateless statics
        // stay correct when "Enter Play Mode Options" skips domain reload.
        public static Font GetFont() => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static Canvas CreateCanvas(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        /// <summary>Buttons need an EventSystem; create one wired to whichever input backend is active.</summary>
        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;

            var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        public static RectTransform CreateRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Stretch(rect, anchorMin, anchorMax);
            return rect;
        }

        public static Text CreateText(Transform parent, string name, string value, int fontSize, TextAnchor alignment,
            Vector2 anchorMin, Vector2 anchorMax, Color? color = null)
        {
            var rect = CreateRect(parent, name, anchorMin, anchorMax);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = GetFont();
            text.text = value;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color ?? UiTheme.Text;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            // Soft drop shadow keeps white text readable on the light sky.
            var shadow = rect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.05f, 0.15f, 0.35f, 0.35f);
            shadow.effectDistance = new Vector2(3f, -4f);
            return text;
        }

        /// <summary>Shows <paramref name="value"/> on one line: never wrapped, and smaller than <paramref name="fontSize"/> only if it would not fit.</summary>
        public static void SetSingleLine(Text text, string value, int fontSize)
        {
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.fontSize = fontSize;
            text.text = value;

            float available = text.rectTransform.rect.width;
            float needed = text.preferredWidth;
            if (available > 0f && needed > available)
                text.fontSize = Mathf.Max(1, Mathf.FloorToInt(fontSize * available / needed));
        }

        public static Button CreateButton(Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax,
            Color color, Action onClick)
        {
            var rect = CreateRect(parent, label + " Button", anchorMin, anchorMax);

            var image = rect.gameObject.AddComponent<Image>();
            image.color = Color.white; // tinted by the button's ColorBlock

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            SetButtonColor(button, color);

            CreateText(rect, "Label", label, 56, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
            button.onClick.AddListener(() => onClick?.Invoke());
            return button;
        }

        /// <summary>Square icon button pinned to the parent's top-right (or top-left) corner.</summary>
        public static Button CreateCornerIconButton(Transform parent, string name, Sprite icon, float size, float margin,
            Action onClick, bool topLeft = false)
        {
            var corner = topLeft ? new Vector2(0f, 1f) : Vector2.one;
            var rect = CreateRect(parent, name, corner, corner);
            rect.pivot = corner;
            rect.sizeDelta = new Vector2(size, size);
            rect.anchoredPosition = new Vector2(topLeft ? margin : -margin, -margin);

            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = icon;
            image.preserveAspect = true;

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            SetButtonColor(button, new Color(1f, 1f, 1f, 0.85f));
            button.onClick.AddListener(() => onClick?.Invoke());
            return button;
        }

        public static Slider CreateSlider(Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color fillColor,
            Action<float> onChanged)
        {
            var root = CreateRect(parent, "Slider", anchorMin, anchorMax);
            root.gameObject.AddComponent<Image>().color = Color.clear; // generous invisible touch area

            var track = CreateRect(root, "Track", new Vector2(0f, 0.38f), new Vector2(1f, 0.62f));
            track.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.15f);

            var fillArea = CreateRect(root, "Fill Area", new Vector2(0f, 0.38f), new Vector2(1f, 0.62f));
            var fill = CreateRect(fillArea, "Fill", Vector2.zero, Vector2.one);
            fill.gameObject.AddComponent<Image>().color = fillColor;

            const float handleSize = 80f;
            var handleArea = CreateRect(root, "Handle Slide Area", Vector2.zero, Vector2.one);
            handleArea.offsetMin = new Vector2(handleSize * 0.5f, 0f);
            handleArea.offsetMax = new Vector2(-handleSize * 0.5f, 0f);

            var handle = CreateRect(handleArea, "Handle", Vector2.zero, new Vector2(0f, 1f));
            handle.sizeDelta = new Vector2(handleSize, 0f);
            var handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.sprite = ProceduralSprites.CreateCircle();
            handleImage.preserveAspect = true;

            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.onValueChanged.AddListener(value => onChanged?.Invoke(value));
            return slider;
        }

        public static void SetButtonColor(Button button, Color color)
        {
            var colors = button.colors;
            colors.normalColor = color;
            colors.selectedColor = color;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.12f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.25f);
            colors.disabledColor = new Color(color.r, color.g, color.b, 0.4f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.05f;
            button.colors = colors;
        }

        public static void Stretch(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
