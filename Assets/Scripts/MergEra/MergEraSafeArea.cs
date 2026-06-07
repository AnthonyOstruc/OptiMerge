using UnityEngine;

namespace MergEra
{
    /// Resizes its RectTransform to match Screen.safeArea so children stay clear of notches,
    /// rounded corners, and home indicators. Reapplies on resolution / orientation changes.
    [RequireComponent(typeof(RectTransform))]
    [DisallowMultipleComponent]
    public class MergEraSafeArea : MonoBehaviour
    {
        RectTransform rt;
        Rect lastSafeArea;
        Vector2Int lastScreenSize;
        ScreenOrientation lastOrientation;

        void Awake()
        {
            rt = GetComponent<RectTransform>();
            Apply();
        }

        void OnEnable()
        {
            Apply();
        }

        void Update()
        {
            // Cheap guards before doing any math — only re-apply on real changes.
            if (Screen.safeArea != lastSafeArea
                || Screen.width != lastScreenSize.x
                || Screen.height != lastScreenSize.y
                || Screen.orientation != lastOrientation)
            {
                Apply();
            }
        }

        void Apply()
        {
            if (rt == null) rt = GetComponent<RectTransform>();
            Rect safe = Screen.safeArea;
            Vector2 screen = new Vector2(Screen.width, Screen.height);
            if (screen.x <= 0 || screen.y <= 0) return;

            Vector2 anchorMin = safe.position;
            Vector2 anchorMax = safe.position + safe.size;
            anchorMin.x /= screen.x;
            anchorMin.y /= screen.y;
            anchorMax.x /= screen.x;
            anchorMax.y /= screen.y;

            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            lastSafeArea = safe;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            lastOrientation = Screen.orientation;
        }
    }
}
