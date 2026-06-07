using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MergEra
{
    /// Full-screen color flash overlay for celebrating big moments (combo x4+, etc.).
    /// Self-instantiates on first use so callers don't need to wire it through the bootstrap.
    public class ScreenFlash : MonoBehaviour
    {
        static ScreenFlash instance;

        Image flashImage;
        Coroutine current;

        /// Get or create the singleton instance.
        public static ScreenFlash Get()
        {
            if (instance != null) return instance;
            var go = new GameObject("ScreenFlash");
            instance = go.AddComponent<ScreenFlash>();
            return instance;
        }

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(this); return; }
            instance = this;
            BuildCanvas();
        }

        void BuildCanvas()
        {
            var canvasGO = new GameObject("FlashCanvas");
            canvasGO.transform.SetParent(transform, false);
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1500; // above everything else

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);

            var img = new GameObject("FlashImage");
            img.transform.SetParent(canvasGO.transform, false);
            var rt = img.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            flashImage = img.AddComponent<Image>();
            flashImage.sprite = MergeSprites.Square;
            flashImage.color = new Color(1f, 1f, 1f, 0f);
            flashImage.raycastTarget = false;
        }

        /// Briefly tint the entire screen the given color.
        /// `intensity` is the peak alpha (0..1); duration is the total flash length.
        public void Flash(Color color, float intensity = 0.45f, float duration = 0.32f)
        {
            if (flashImage == null) return;
            if (current != null) StopCoroutine(current);
            current = StartCoroutine(FlashRoutine(color, intensity, duration));
        }

        IEnumerator FlashRoutine(Color color, float intensity, float duration)
        {
            Color peak = color; peak.a = intensity;
            Color clear = color; clear.a = 0f;

            float fadeIn = duration * 0.15f;
            float t = 0f;
            while (t < fadeIn)
            {
                t += Time.unscaledDeltaTime;
                flashImage.color = Color.Lerp(clear, peak, t / fadeIn);
                yield return null;
            }

            float fadeOut = duration * 0.85f;
            t = 0f;
            while (t < fadeOut)
            {
                t += Time.unscaledDeltaTime;
                flashImage.color = Color.Lerp(peak, clear, t / fadeOut);
                yield return null;
            }
            flashImage.color = clear;
        }
    }
}
