using UnityEngine;
using UnityEngine.UI;

namespace MergEra
{
    /// World-space "×3!" combo callout that pops at a merge location, floats up, and fades.
    /// Lives on a tiny WorldSpace Canvas so it sits in the playfield (rather than overlay).
    public class ComboFloater : MonoBehaviour
    {
        public float lifetime = 0.9f;
        public float floatDistance = 1.2f;
        public float popPeak = 1.35f;
        public float popDuration = 0.15f;
        public float restScale = 1f;

        Text text;
        Vector3 startWorldPos;
        Vector3 baseScaleAxis;
        float startTime;

        /// Spawn a floater at the given world position. `comboLength` controls the label
        /// (`×N!`) and the color intensity.
        public static void Spawn(Vector3 worldPos, int comboLength)
        {
            var go = new GameObject($"ComboFloater_x{comboLength}");
            go.transform.position = worldPos + Vector3.up * 0.45f;
            // Small canvas scale so the text sits at a sensible world size relative to merge tiles.
            go.transform.localScale = Vector3.one * 0.012f;

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 200;
            go.AddComponent<CanvasScaler>();

            var textGo = new GameObject("Text");
            textGo.transform.SetParent(go.transform, false);
            var rt = textGo.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(420, 140);

            var t = textGo.AddComponent<Text>();
            t.text = $"×{comboLength}!";
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (t.font == null) t.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            t.fontSize = 80;
            t.color = ColorForCombo(comboLength);
            t.alignment = TextAnchor.MiddleCenter;
            t.fontStyle = FontStyle.Bold;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;

            // Drop a subtle shadow underneath so it reads on busy backgrounds.
            var shadow = textGo.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
            shadow.effectDistance = new Vector2(0f, -4f);

            var floater = go.AddComponent<ComboFloater>();
            floater.text = t;
            floater.baseScaleAxis = go.transform.localScale;
        }

        void Start()
        {
            startWorldPos = transform.position;
            startTime = Time.unscaledTime;
        }

        void Update()
        {
            float age = Time.unscaledTime - startTime;
            float life = Mathf.Clamp01(age / lifetime);
            if (life >= 1f)
            {
                Destroy(gameObject);
                return;
            }

            // Float upward in world space.
            transform.position = startWorldPos + Vector3.up * (floatDistance * life);

            // Scale pop: 0 → peak in popDuration seconds, then settle to restScale.
            float scaleK;
            if (age < popDuration)
                scaleK = Mathf.Lerp(0.2f, popPeak, age / popDuration);
            else
                scaleK = Mathf.Lerp(popPeak, restScale, Mathf.Min(1f, (age - popDuration) / 0.25f));
            transform.localScale = baseScaleAxis * scaleK;

            // Hold opaque for the first 60% of life, then fade out.
            float alpha = life < 0.6f ? 1f : 1f - (life - 0.6f) / 0.4f;
            if (text != null)
            {
                var c = text.color; c.a = alpha; text.color = c;
            }
        }

        static Color ColorForCombo(int combo)
        {
            if (combo <= 2) return new Color(1f, 0.85f, 0.30f);   // gold
            if (combo == 3) return new Color(1f, 0.55f, 0.18f);   // orange
            if (combo == 4) return new Color(1f, 0.32f, 0.22f);   // red-orange
            return new Color(1f, 0.25f, 0.65f);                    // hot pink for x5+
        }
    }
}
