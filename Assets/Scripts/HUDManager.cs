using UnityEngine;
using UnityEngine.UI;
using MergEra;

public class HUDManager : MonoBehaviour
{
    public static HUDManager Instance;

    private Text scoreText;
    private Text chargesText;
    private Text bestText;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        CreateHUD();
    }

    void CreateHUD()
    {
        GameObject canvasGO = new GameObject("HUD Canvas");
        canvasGO.transform.SetParent(transform, false);
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        GameObject header = new GameObject("HeaderPanel");
        header.transform.SetParent(canvasGO.transform, false);
        RectTransform headerRt = header.AddComponent<RectTransform>();
        headerRt.anchorMin = new Vector2(0f, 1f);
        headerRt.anchorMax = new Vector2(1f, 1f);
        headerRt.pivot = new Vector2(0.5f, 1f);
        headerRt.anchoredPosition = Vector2.zero;
        headerRt.sizeDelta = new Vector2(0f, 126f);
        Image headerBg = header.AddComponent<Image>();
        headerBg.sprite = MergEraUIArt.HudHeader != null ? MergEraUIArt.HudHeader : null;
        headerBg.color = MergEraUIArt.HudHeader != null ? Color.white : new Color(1f, 0.97f, 0.90f, 0.94f);
        headerBg.preserveAspect = false;
        headerBg.raycastTarget = false;

        chargesText = CreateText(canvasGO.transform, "ChargesText", "Charges: 5/5", font,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(36, -40), TextAnchor.UpperLeft, new Vector2(300, 70));

        scoreText = CreateText(canvasGO.transform, "ScoreText", "Score: 0", font,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0, -40), TextAnchor.UpperCenter, new Vector2(360, 70));

        bestText = CreateText(canvasGO.transform, "BestText", "Best: -", font,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-36, -40), TextAnchor.UpperRight, new Vector2(300, 70));
    }

    Text CreateText(Transform parent, string name, string content, Font font,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 anchoredPos, TextAnchor align, Vector2 sizeDelta)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        Text t = go.AddComponent<Text>();
        t.text = content;
        t.fontSize = 34;
        t.color = new Color(0.22f, 0.18f, 0.14f, 1f);
        t.alignment = align;
        t.font = font;
        t.fontStyle = FontStyle.Bold;
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 20;
        t.resizeTextMaxSize = 34;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        return t;
    }

    public void SetScore(int score) { if (scoreText != null) scoreText.text = $"Score: {score:N0}"; }
    public void SetCharges(int current, int max) { if (chargesText != null) chargesText.text = $"Charges: {current}/{max}"; }
    public void SetBest(string tierName) { if (bestText != null) bestText.text = $"Best: {tierName}"; }
}
