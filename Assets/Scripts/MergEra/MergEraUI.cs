#if false
using UnityEngine;
using UnityEngine.UI;

namespace MergEra
{
    // Import sentinel: remove after Unity picks this script up.
    /// Static UI factory shared by every panel. Centralises the canvas, backdrop, font lookup,
    /// and the MakeText/MakeButton helpers that every hand-rolled panel would otherwise
    /// re-declare locally. Panel code can then stay focused on layout, not boilerplate.
    public static class MergEraUI
    {
        static Font cachedFont;

        public static Font Font
        {
            get
            {
                if (cachedFont == null)
                {
                    cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (cachedFont == null) cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                return cachedFont;
            }
        }

        public static Canvas BuildModalCanvas(GameObject host, string canvasName, int sortingOrder)
        {
            var canvasGO = new GameObject(canvasName);
            canvasGO.transform.SetParent(host.transform, false);
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static GameObject BuildFullscreenRoot(Canvas canvas, string name = "Root")
        {
            var root = new GameObject(name);
            root.transform.SetParent(canvas.transform, false);
            var rt = root.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            // Auto-fits to Screen.safeArea so notch / home indicator never clip panel content.
            // Backdrops parented to root will also respect safe area — the small unhandled
            // strips (notch corner, home indicator gutter) sit behind the device chrome anyway.
            root.AddComponent<MergEraSafeArea>();
            return root;
        }

        /// Full-screen dimmed image that fills `parent`. If `onClick` is supplied, the backdrop
        /// captures clicks (typically wired to Hide so tapping outside the card closes the modal).
        public static Image BuildBackdrop(Transform parent, Color color, UnityEngine.Events.UnityAction onClick = null)
        {
            var backdrop = new GameObject("Backdrop");
            backdrop.transform.SetParent(parent, false);
            var rt = backdrop.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = backdrop.AddComponent<Image>();
            img.sprite = MergeSprites.Square;
            img.color = color;

            if (onClick != null)
            {
                var btn = backdrop.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(onClick);
            }
            return img;
        }

        public static Text MakeText(Transform parent, string name, string content,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, TextAnchor align, int size, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            var t = go.AddComponent<Text>();
            t.text = content;
            t.font = Font;
            t.fontSize = size;
            t.color = Color.white;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Button MakeButton(Transform parent, string name, string label,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, Vector2 sizeDelta, int fontSize, Color bgColor,
            UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            var bg = MergEraStyle.SetRoundedBg(go, MergEraStyle.CornerButton, bgColor);
            MergEraStyle.AddShadow(bg, 0.18f, -3f);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(onClick);
            MergEraStyle.StyleButton(btn, bgColor);
            go.AddComponent<UIButtonPress>();

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);
            var labelRt = labelGo.AddComponent<RectTransform>();
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = Vector2.zero;
            labelRt.offsetMax = Vector2.zero;

            var t = labelGo.AddComponent<Text>();
            t.text = label;
            t.font = Font;
            t.fontSize = fontSize;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = MergEraStyle.ButtonText(bgColor);
            t.fontStyle = FontStyle.Bold;
            t.raycastTarget = false;
            return btn;
        }

        /// Standard top-right close button — the "X" rendered in elevated background.
        public static Button MakeCloseButton(Transform parent, UnityEngine.Events.UnityAction onClick)
        {
            return MakeButton(parent, "Close", "X",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-30f, -30f), new Vector2(80f, 80f), 48,
                MergEraStyle.BgElevated, onClick);
        }
    }
}
#endif
