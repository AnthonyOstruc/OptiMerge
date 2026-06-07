using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MergEra
{
    /// Attach to a panel card. Whenever the GameObject is activated, scales from 0.88
    /// up to its target scale with an ease-out cubic. Uses unscaled time so it still
    /// animates while Time.timeScale = 0 (e.g. game-over / pause modals).
    public class UIPopIn : MonoBehaviour
    {
        public float duration = 0.18f;
        [Range(0.5f, 1f)] public float startScale = 0.88f;

        Vector3 targetScale = Vector3.one;
        float elapsed;
        bool running;
        bool targetCaptured;

        void Awake()
        {
            // Capture the design-time scale ONCE. Capturing in OnEnable was a bug — if the
            // GameObject deactivated mid-animation (e.g. Hide() right after construction),
            // the next OnEnable would snapshot the in-progress smaller scale as the new target,
            // shrinking the panel a bit more each cycle until buttons missed their hit area.
            targetScale = transform.localScale;
            if (targetScale == Vector3.zero) targetScale = Vector3.one;
            targetCaptured = true;
        }

        void OnEnable()
        {
            if (!targetCaptured)
            {
                targetScale = transform.localScale;
                if (targetScale == Vector3.zero) targetScale = Vector3.one;
                targetCaptured = true;
            }
            transform.localScale = targetScale * startScale;
            elapsed = 0f;
            running = true;
        }

        void Update()
        {
            if (!running) return;
            elapsed += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(elapsed / Mathf.Max(0.0001f, duration));
            float ease = 1f - Mathf.Pow(1f - k, 3f); // ease-out cubic
            transform.localScale = Vector3.LerpUnclamped(targetScale * startScale, targetScale, ease);
            if (k >= 1f)
            {
                transform.localScale = targetScale;
                running = false;
            }
        }
    }

    /// UI-space confetti emitter. Spawns N small Image pieces at the GameObject's center,
    /// gives each a random outward velocity, lets gravity pull them down, fades the alpha as
    /// they fall, then destroys them. Lives entirely in screen space so it shows above any
    /// canvas it's attached to. Time.unscaledDeltaTime so it animates over paused gameplay.
    public class UIConfetti : MonoBehaviour
    {
        public int pieces = 36;
        public float duration = 2.0f;
        public float launchVelocityMin = 280f;
        public float launchVelocityMax = 760f;
        public float spreadAngleDeg = 140f;     // total cone width pointing up
        public float gravity = -1100f;
        public Vector2 pieceSize = new Vector2(22f, 22f);

        public void Burst(Color baseTint)
        {
            StartCoroutine(BurstRoutine(baseTint));
        }

        IEnumerator BurstRoutine(Color baseTint)
        {
            Color[] palette = {
                MergEraStyle.Gold,
                MergEraStyle.Primary,
                MergEraStyle.Success,
                MergEraStyle.Accent,
                MergEraStyle.Warning,
                baseTint,
                Color.white,
            };

            for (int i = 0; i < pieces; i++)
            {
                var pieceGo = new GameObject($"Confetti_{i}");
                pieceGo.transform.SetParent(transform, false);
                var rt = pieceGo.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = pieceSize * Random.Range(0.7f, 1.4f);

                var img = pieceGo.AddComponent<Image>();
                img.raycastTarget = false;
                img.sprite = (i % 3 == 0) ? MergeSprites.RoundedRect(6) : MergeSprites.Circle;
                if (img.sprite != MergeSprites.Circle) img.type = Image.Type.Sliced;
                img.color = palette[Random.Range(0, palette.Length)];

                // Aim each piece somewhere in a cone pointing up.
                float angleDeg = 90f + Random.Range(-spreadAngleDeg * 0.5f, spreadAngleDeg * 0.5f);
                float rad = angleDeg * Mathf.Deg2Rad;
                float speed = Random.Range(launchVelocityMin, launchVelocityMax);
                Vector2 velocity = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * speed;
                float spin = Random.Range(-540f, 540f);
                StartCoroutine(AnimatePiece(rt, img, velocity, spin));
            }

            yield return null;
        }

        IEnumerator AnimatePiece(RectTransform rt, Image img, Vector2 velocity, float spinDegPerSec)
        {
            float t = 0f;
            Vector2 pos = Vector2.zero;
            float rotation = 0f;
            while (t < duration && rt != null)
            {
                float dt = Time.unscaledDeltaTime;
                t += dt;
                velocity.y += gravity * dt;
                pos += velocity * dt;
                rotation += spinDegPerSec * dt;
                rt.anchoredPosition = pos;
                rt.localRotation = Quaternion.Euler(0f, 0f, rotation);

                // Fade out over the last 40% of life.
                float life = t / duration;
                float alpha = life < 0.6f ? 1f : 1f - (life - 0.6f) / 0.4f;
                var c = img.color; c.a = Mathf.Clamp01(alpha); img.color = c;

                yield return null;
            }
            if (rt != null) Destroy(rt.gameObject);
        }
    }

    /// Continuous "heartbeat" pulse for drawing attention to a UI element (the current
    /// level node, an unclaimed reward, etc.). Uses unscaled time so the pulse keeps
    /// going even when the game pauses (Time.timeScale = 0).
    public class UIPulse : MonoBehaviour
    {
        [Range(0.5f, 1.5f)] public float minScale = 1.00f;
        [Range(0.5f, 1.5f)] public float maxScale = 1.10f;
        [Tooltip("Seconds for one full small→big→small cycle.")]
        public float period = 1.1f;

        Vector3 baseScale = Vector3.one;
        float startTime;

        void OnEnable()
        {
            // Capture the scale at the moment we become active so we pulse around the
            // existing local scale rather than overriding it.
            baseScale = transform.localScale;
            if (baseScale == Vector3.zero) baseScale = Vector3.one;
            startTime = Time.unscaledTime;
        }

        void Update()
        {
            float t = (Time.unscaledTime - startTime) / Mathf.Max(0.05f, period);
            float wave = (Mathf.Sin(t * Mathf.PI * 2f) + 1f) * 0.5f; // 0..1
            float k = Mathf.Lerp(minScale, maxScale, wave);
            transform.localScale = baseScale * k;
        }
    }

    /// Button press feedback. Implemented as IPointerClickHandler so the scale bounce fires
    /// only on a confirmed click — never while the pointer is being held down, which would
    /// shrink the button mid-press and prevent Unity from registering the click at all.
    /// Visual press feedback during hold is provided by Button.colors (ColorBlock).
    public class UIButtonPress : MonoBehaviour, IPointerClickHandler
    {
        public float bounceScale = 0.92f;
        public float duration = 0.12f;

        Coroutine current;
        Vector3 baseScale = Vector3.one;
        bool baseScaleCaptured;

        void Awake()
        {
            CaptureBaseScale();
        }

        void OnEnable()
        {
            CaptureBaseScale();
            transform.localScale = baseScale;
        }

        void OnDisable()
        {
            current = null;
            if (baseScaleCaptured) transform.localScale = baseScale;
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (!isActiveAndEnabled || !gameObject.activeInHierarchy) return;
            if (current != null) StopCoroutine(current);
            current = StartCoroutine(Bounce());
        }

        IEnumerator Bounce()
        {
            CaptureBaseScale();
            Vector3 small = baseScale * bounceScale;
            float half = duration * 0.5f;
            float t = 0f;
            while (t < half)
            {
                t += Time.unscaledDeltaTime;
                transform.localScale = Vector3.Lerp(baseScale, small, t / half);
                yield return null;
            }
            t = 0f;
            while (t < half)
            {
                t += Time.unscaledDeltaTime;
                transform.localScale = Vector3.Lerp(small, baseScale, t / half);
                yield return null;
            }
            transform.localScale = baseScale;
            current = null;
        }

        void CaptureBaseScale()
        {
            if (baseScaleCaptured) return;
            baseScale = transform.localScale;
            if (baseScale == Vector3.zero) baseScale = Vector3.one;
            baseScaleCaptured = true;
        }
    }
}
