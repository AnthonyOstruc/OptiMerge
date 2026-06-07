using UnityEngine;
using UnityEngine.UI;

namespace MergEra
{
    /// Full-screen celebration shown when the player crosses a major lifetime-win milestone
    /// (50 / 100 / 250 / 500 wins). Routine 10-win gifts use the in-HUD toast instead.
    /// Visual: tinted backdrop, big trophy circle, bold milestone title, reward summary,
    /// confetti burst, CONTINUE button.
    public class MilestonePanel : MonoBehaviour
    {
        public PlayerProfile profile;

        Canvas canvas;
        GameObject root;
        Font font;

        Image backdrop;
        Image trophyOuter;
        Image trophyInner;
        Text trophyValue;
        Text titleText;
        Text subtitleText;
        Text rewardText;
        Transform confettiHost;
        UIConfetti confetti;

        LevelMilestoneDefinition pending;
        bool isOpen;
        float resumeTimeScale = 1f;

        void Start()
        {
            if (profile == null) profile = PlayerProfile.Instance != null ? PlayerProfile.Instance : FindAnyObjectByType<PlayerProfile>();
            BuildCanvas();
            BuildLayout();
            Hide();

            if (profile != null) profile.OnLevelMilestoneReached += Show;
        }

        void OnDestroy()
        {
            if (profile != null) profile.OnLevelMilestoneReached -= Show;
        }

        public void Show(LevelMilestoneDefinition def)
        {
            if (def == null) return;
            pending = def;
            if (!isOpen)
            {
                resumeTimeScale = Time.timeScale == 0f ? 1f : Time.timeScale;
                Time.timeScale = 0f;
                isOpen = true;
            }
            if (root != null) root.SetActive(true);
            Refresh();
            if (confetti != null) confetti.Burst(def.accentColor);
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayLevelUp();
        }

        public void Hide()
        {
            if (isOpen)
            {
                Time.timeScale = resumeTimeScale;
                isOpen = false;
            }
            if (root != null) root.SetActive(false);
        }

        void Refresh()
        {
            if (pending == null) return;
            var tint = pending.accentColor;

            if (backdrop != null) backdrop.color = MergEraStyle.Lerp(tint, Color.black, 0.6f).With(0.92f);
            if (trophyOuter != null) trophyOuter.color = tint;
            if (trophyInner != null) trophyInner.color = MergEraStyle.Lerp(tint, Color.white, 0.45f);
            if (trophyValue != null) trophyValue.text = pending.winsRequired.ToString();
            // Resolve title/subtitle via locale keyed by winsRequired (e.g. milestone.50_title).
            // The string fields on the definition stay as the English fallback if keys missing.
            string locTitle = MergEraLocale.Get($"milestone.{pending.winsRequired}_title");
            string locSubtitle = MergEraLocale.Get($"milestone.{pending.winsRequired}_subtitle");
            if (titleText != null) titleText.text = locTitle == $"milestone.{pending.winsRequired}_title" ? pending.title : locTitle;
            if (subtitleText != null) subtitleText.text = locSubtitle == $"milestone.{pending.winsRequired}_subtitle" ? pending.subtitle : locSubtitle;
            if (rewardText != null) rewardText.text = FormatReward(pending);
        }

        static string FormatReward(LevelMilestoneDefinition def)
        {
            string s = "";
            if (def.rewardCoins > 0) s += MergEraLocale.Format("milestone.reward_coins_format", def.rewardCoins.ToString("N0"));
            if (def.rewardGems > 0) s += (s.Length > 0 ? "  ·  " : "") + MergEraLocale.Format("milestone.reward_gems_format", def.rewardGems.ToString("N0"));
            if (def.boosterChargesEach > 0)
            {
                int total = def.boosterChargesEach * Boosters.All.Length;
                s += (s.Length > 0 ? "\n" : "") + MergEraLocale.Format("milestone.reward_boosters_format", def.boosterChargesEach, total);
            }
            return string.IsNullOrEmpty(s) ? MergEraLocale.Get("milestone.mastery") : s;
        }

        void OnContinueClicked()
        {
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            Hide();
        }

        // ===== UI build =====

        void BuildCanvas()
        {
            var canvasGO = new GameObject("MilestonePanelCanvas");
            canvasGO.transform.SetParent(transform, false);
            canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Above era transition (1400) so a level that crosses both a new era AND a
            // milestone shows the rarer milestone celebration on top.
            canvas.sortingOrder = 1410;

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();

            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        void BuildLayout()
        {
            root = new GameObject("Root");
            root.transform.SetParent(canvas.transform, false);
            var rootRt = root.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            var bdGo = new GameObject("Backdrop");
            bdGo.transform.SetParent(root.transform, false);
            var bdRt = bdGo.AddComponent<RectTransform>();
            bdRt.anchorMin = Vector2.zero;
            bdRt.anchorMax = Vector2.one;
            bdRt.offsetMin = Vector2.zero;
            bdRt.offsetMax = Vector2.zero;
            backdrop = bdGo.AddComponent<Image>();
            backdrop.sprite = MergeSprites.Square;
            backdrop.color = new Color(0f, 0f, 0f, 0.9f);
            backdrop.raycastTarget = true;
            var bdBtn = bdGo.AddComponent<Button>();
            bdBtn.transition = Selectable.Transition.None;
            bdBtn.onClick.AddListener(OnContinueClicked);

            // Confetti host (sized 1×1 so the burst originates from the center of the screen).
            var confGo = new GameObject("Confetti");
            confGo.transform.SetParent(root.transform, false);
            var confRt = confGo.AddComponent<RectTransform>();
            confRt.anchorMin = new Vector2(0.5f, 0.4f);
            confRt.anchorMax = new Vector2(0.5f, 0.4f);
            confRt.pivot = new Vector2(0.5f, 0.5f);
            confRt.sizeDelta = new Vector2(20, 20);
            confettiHost = confGo.transform;
            confetti = confGo.AddComponent<UIConfetti>();
            confetti.pieces = 50;

            // Central content card (transparent — we want the backdrop tint to dominate).
            var card = new GameObject("CardStack");
            card.transform.SetParent(root.transform, false);
            var cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(940, 1200);
            cardRt.anchoredPosition = Vector2.zero;
            card.AddComponent<UIPopIn>();

            // Trophy: outer ring + lighter inner disc + big number inside.
            var ringGo = new GameObject("TrophyOuter");
            ringGo.transform.SetParent(card.transform, false);
            var ringRt = ringGo.AddComponent<RectTransform>();
            ringRt.anchorMin = new Vector2(0.5f, 1f);
            ringRt.anchorMax = new Vector2(0.5f, 1f);
            ringRt.pivot = new Vector2(0.5f, 1f);
            ringRt.anchoredPosition = new Vector2(0, -100);
            ringRt.sizeDelta = new Vector2(360, 360);
            trophyOuter = ringGo.AddComponent<Image>();
            trophyOuter.sprite = MergeSprites.Circle;
            trophyOuter.raycastTarget = false;
            ringGo.AddComponent<UIPulse>();

            var innerGo = new GameObject("TrophyInner");
            innerGo.transform.SetParent(ringGo.transform, false);
            var innerRt = innerGo.AddComponent<RectTransform>();
            innerRt.anchorMin = new Vector2(0.5f, 0.5f);
            innerRt.anchorMax = new Vector2(0.5f, 0.5f);
            innerRt.pivot = new Vector2(0.5f, 0.5f);
            innerRt.sizeDelta = new Vector2(260, 260);
            trophyInner = innerGo.AddComponent<Image>();
            trophyInner.sprite = MergeSprites.Circle;
            trophyInner.raycastTarget = false;

            trophyValue = MakeText(card.transform, "TrophyValue", "50",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -200), TextAnchor.MiddleCenter, 130, new Vector2(360, 200));
            trophyValue.color = Color.white;
            trophyValue.fontStyle = FontStyle.Bold;
            MergEraStyle.AddShadow(trophyValue, 0.7f, -4f);

            titleText = MakeText(card.transform, "Title", "",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -480), TextAnchor.UpperCenter, 70, new Vector2(920, 90));
            titleText.color = Color.white;
            titleText.fontStyle = FontStyle.Bold;
            MergEraStyle.AddShadow(titleText, 0.65f, -3f);

            subtitleText = MakeText(card.transform, "Subtitle", "Master of the early eras",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -580), TextAnchor.UpperCenter, 30, new Vector2(900, 50));
            subtitleText.color = Color.white.With(0.85f);

            // Reward pill behind the reward text so it stands out.
            var rewardBg = new GameObject("RewardBg");
            rewardBg.transform.SetParent(card.transform, false);
            var rbRt = rewardBg.AddComponent<RectTransform>();
            rbRt.anchorMin = new Vector2(0.5f, 1f);
            rbRt.anchorMax = new Vector2(0.5f, 1f);
            rbRt.pivot = new Vector2(0.5f, 1f);
            rbRt.anchoredPosition = new Vector2(0, -670);
            rbRt.sizeDelta = new Vector2(820, 200);
            var rbImg = MergEraStyle.SetRoundedBg(rewardBg, MergEraStyle.CornerCard, new Color(0f, 0f, 0f, 0.35f));
            rbImg.raycastTarget = false;

            rewardText = MakeText(card.transform, "Reward", "",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -680), TextAnchor.UpperCenter, 30, new Vector2(800, 200));
            rewardText.color = MergEraStyle.Gold;
            rewardText.fontStyle = FontStyle.Bold;

            // Continue button.
            var btn = MakeButton(card.transform, "Continue", MergEraLocale.Get("milestone.continue"),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 60), new Vector2(740, 150), 52,
                MergEraStyle.Success, OnContinueClicked);
            btn.gameObject.AddComponent<UIPulse>();
        }

        Text MakeText(Transform parent, string name, string content,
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
            t.font = font;
            t.fontSize = size;
            t.color = Color.white;
            t.alignment = align;
            MergEraStyle.FitText(t, Mathf.Max(14, size - 16));
            t.raycastTarget = false;
            return t;
        }

        Button MakeButton(Transform parent, string name, string label,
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
            MergEraStyle.AddShadow(bg, 0.22f, -4f);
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
            t.font = font;
            t.fontSize = fontSize;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = MergEraStyle.ButtonText(bgColor);
            t.fontStyle = FontStyle.Bold;
            MergEraStyle.FitText(t, Mathf.Max(16, fontSize - 18));
            t.raycastTarget = false;
            return btn;
        }
    }
}
