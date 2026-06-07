using System.Collections;
using UnityEngine;

namespace MergEra
{
    /// Attach to the main camera (or any transform). Shake() applies a brief random offset
    /// and snaps the transform back when done.
    public class CameraShake : MonoBehaviour
    {
        public static CameraShake Instance { get; private set; }

        Vector3 basePosition;
        Coroutine current;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            basePosition = transform.localPosition;
        }

        public void Shake(float magnitude = 0.15f, float duration = 0.15f)
        {
            if (current != null) StopCoroutine(current);
            current = StartCoroutine(ShakeRoutine(magnitude, duration));
        }

        IEnumerator ShakeRoutine(float magnitude, float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float falloff = 1f - (t / duration);
                Vector2 offset = Random.insideUnitCircle * magnitude * falloff;
                transform.localPosition = basePosition + new Vector3(offset.x, offset.y, 0f);
                yield return null;
            }
            transform.localPosition = basePosition;
            current = null;
        }
    }
}
