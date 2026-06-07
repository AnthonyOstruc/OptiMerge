#if false
using UnityEngine;
using UnityEngine.UI;

namespace MergEra
{
    // Import sentinel: remove after Unity picks this script up.
    /// Modal listing every lifetime achievement. Each card has an icon swatch, a progress bar,
    /// a reward summary, and a CLAIM button that activates once the target is hit. Scrolls
    /// vertically because the catalog (12 tiered entries) is taller than the visible card.
    public class AchievementsPanel : ModalPanel
    {
        public PlayerProfile profile;

        Transform cardHost;
        ScrollRect scrollRect;

        void Start()
        {
            if (profile == null) profile = PlayerProfile.Instance != null ? PlayerProfile.Instance : FindAnyObjectByType<PlayerProfile>();
            InitializeModal("AchievementsCanvas", 1295);
            if (profile != null)
            {
                profile.OnAchievementClaimed += HandleRefresh;
                profile.OnLifetimeStatsChanged += HandleRefresh;
            }
        }

        void OnDestroy()
        {
            if (profile != null)
            {
                profile.OnAchievementClaimed -= HandleRefresh;
                profile.OnLifetimeStatsChanged -= HandleRefresh;
            }
        }

        void HandleRefresh()
        {
            if (isOpen) Refresh();
        }

        protected override void OnShow()
        {
            Refresh();
            if (scrollRect != null) scrollRect.verticalNormalizedPosition = 1f;
        }

        void Refresh()
        {
            if (cardHost == null || profile == null) return;
            for (int i = cardHost.childCount - 1; i >= 0; i--)
            {
                var child = cardHost.GetChild(i);
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }

            var defs = Achievements.All;
            for (int i = 0; i < defs.Length; i++)
                BuildAchievementCard(defs[i]);
        }

        void BuildAchievementCard(AchievementDef def)
        {
            int current = profile.GetAchievementStat(def.statKey);
            bool complete = current >= def.target;
            bool claimed = profile.IsAchievementClaimed(def.id);

            var card = new GameObject($"Ach_{def.id}");
            card.transform.SetParent(cardHost, false);
            var rt = card.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(820f, 200f);

            Color bg = claimed
                ? MergEraStyle.Success.With(0.28f)
                : complete ? MergEraStyle.Gold.With(0.30f) : MergEraStyle.BgElevated.With(0.92f);
            var bgImg = MergEraStyle.SetRoundedBg(card, MergEraStyle.CornerButton, bg);
            MergEraStyle.AddShadow(bgImg, 0.16f, -3f);
            bgImg.raycastTarget = false;

            BuildSwatch(card.transform, def);

            // Title (top, right of swatch).
            var titleText = MergEraUI.MakeText(card.transform, "Title", LocalizedTitle(def),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(160f, -18f), TextAnchor.UpperLeft, 30,
                new Vector2(440f, 44f));
            titleText.color = MergEraStyle.TextPrimary;
            titleText.fontStyle = FontStyle.Bold;

            // Description below title — supports {0}=current, {1}=target.
            string desc = LocalizedDescription(def, Mathf.Min(current, def.target));
            var descText = MergEraUI.MakeText(card.transform, "Desc", desc,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(160f, -62f), TextAnchor.UpperLeft, 26,
                new Vector2(440f, 44f));
            descText.color = MergEraStyle.TextSecondary;

            float fraction = def.target > 0 ? Mathf.Clamp01((float)current / def.target) : 0f;
            Color fillColor = claimed ? MergEraStyle.Success : (complete ? MergEraStyle.Gold : def.accentColor);
            BuildProgressBar(card.transform, fraction, fillColor);

            // Reward summary (bottom-left under bar).
            var rewardText = MergEraUI.MakeText(card.transform, "Reward", RewardFormatter.Format(def),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(160f, 8f), TextAnchor.LowerLeft, 24,
                new Vector2(440f, 38f));
            rewardText.color = MergEraStyle.Gold;
            rewardText.fontStyle = FontStyle.Bold;

            // Claim button on the right side.
            string label;
            Color btnColor;
            bool interactable;
            if (claimed) { label = MergEraLocale.Get("achievement.claimed"); btnColor = MergEraStyle.BgPlayfield; interactable = false; }
            else if (complete) { label = MergEraLocale.Get("achievement.claim"); btnColor = MergEraStyle.Success; interactable = true; }
            else { label = MergEraLocale.Get("achievement.locked"); btnColor = MergEraStyle.BgPlayfield; interactable = false; }

            var capturedDef = def;
            var btn = MergEraUI.MakeButton(card.transform, "Claim", label,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-22f, 0f), new Vector2(220f, 84f), 26, btnColor,
                () => OnClaimClicked(capturedDef));
            btn.interactable = interactable;
            if (complete && !claimed) btn.gameObject.AddComponent<UIPulse>();
        }

        /// Locale-aware title resolution. The `title` on the definition is the English fallback.
        static string LocalizedTitle(AchievementDef def)
        {
            string key = $"achievement.{def.id}_title";
            string val = MergEraLocale.Get(key);
            return val == key ? def.title : val;
        }

        /// Description templates are shared by stat type (all "win N levels" achievements share
        /// the same template) — keyed on `statKey` rather than per-id to avoid duplicate strings.
        static string LocalizedDescription(AchievementDef def, int current)
        {
            string key;
            switch (def.statKey)
            {
                case AchievementStat.LevelsWon:     key = "achievement.wins_format"; break;
                case AchievementStat.TotalMerges:   key = "achievement.merges_format"; break;
                case AchievementStat.BestCombo:     key = "achievement.combo_format"; break;
                case AchievementStat.ThreeStarWins: key = "achievement.three_star_format"; break;
                case AchievementStat.HighestEra:    key = def.target >= 5 ? "achievement.era_all" : "achievement.era_format"; break;
                case AchievementStat.CoinsEarned:   key = "achievement.coins_format"; break;
                default: return string.Format(def.description, current, def.target);
            }
            string template = MergEraLocale.Get(key);
            if (template == key) return string.Format(def.description, current, def.target);
            try { return string.Format(template, current, def.target); }
            catch (System.FormatException) { return template; }
        }

        static void BuildSwatch(Transform parent, AchievementDef def)
        {
            var swatchGo = new GameObject("Swatch");
            swatchGo.transform.SetParent(parent, false);
            var swatchRt = swatchGo.AddComponent<RectTransform>();
            swatchRt.anchorMin = new Vector2(0f, 0.5f);
            swatchRt.anchorMax = new Vector2(0f, 0.5f);
            swatchRt.pivot = new Vector2(0.5f, 0.5f);
            swatchRt.anchoredPosition = new Vector2(80f, 0f);
            swatchRt.sizeDelta = new Vector2(110f, 110f);
            var swatchImg = MergEraStyle.SetRoundedBg(swatchGo, MergEraStyle.CornerButton, def.accentColor);
            swatchImg.raycastTarget = false;

            var glyph = MergEraUI.MakeText(swatchGo.transform, "Glyph", string.IsNullOrEmpty(def.iconGlyph) ? "*" : def.iconGlyph,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, TextAnchor.MiddleCenter, 64, Vector2.zero);
            glyph.color = MergEraStyle.ButtonText(def.accentColor);
            glyph.fontStyle = FontStyle.Bold;
        }

        static void BuildProgressBar(Transform parent, float fraction, Color fillColor)
        {
            var trackGo = new GameObject("Track");
            trackGo.transform.SetParent(parent, false);
            var trackRt = trackGo.AddComponent<RectTransform>();
            trackRt.anchorMin = new Vector2(0f, 0f);
            trackRt.anchorMax = new Vector2(1f, 0f);
            trackRt.pivot = new Vector2(0.5f, 0.5f);
            trackRt.anchoredPosition = new Vector2(0f, 50f);
            trackRt.offsetMin = new Vector2(160f, 38f);
            trackRt.offsetMax = new Vector2(-260f, 62f);
            var trackImg = MergEraStyle.SetRoundedBg(trackGo, MergEraStyle.CornerPill, MergEraStyle.BgPlayfield.With(0.55f));
            trackImg.raycastTarget = false;

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(trackGo.transform, false);
            var fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
            fillRt.pivot = new Vector2(0f, 0.5f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            var fillImg = MergEraStyle.SetRoundedBg(fillGo, MergEraStyle.CornerPill, fillColor);
            fillImg.raycastTarget = false;
        }

        void OnClaimClicked(AchievementDef def)
        {
            if (profile == null || def == null) return;
            profile.TryClaimAchievement(def);
        }

        void OnCloseClicked()
        {
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            Hide();
        }

        protected override void BuildLayout()
        {
            MergEraUI.BuildBackdrop(root.transform, new Color(0f, 0f, 0f, 0.75f), OnCloseClicked);

            var card = new GameObject("Card");
            card.transform.SetParent(root.transform, false);
            var cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(940f, 1500f);
            cardRt.anchoredPosition = Vector2.zero;
            MergEraStyle.SetRoundedBg(card, MergEraStyle.CornerCard, MergEraStyle.BgSurface);
            card.AddComponent<UIPopIn>();

            MergEraUI.MakeCloseButton(card.transform, OnCloseClicked);

            var header = MergEraUI.MakeText(card.transform, "Header", MergEraLocale.Get("achievements.header"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -68f), TextAnchor.UpperCenter, 56, new Vector2(800f, 80f));
            header.color = MergEraStyle.Gold;
            header.fontStyle = FontStyle.Bold;
            MergEraStyle.AddShadow(header);

            var subtitle = MergEraUI.MakeText(card.transform, "Subtitle", MergEraLocale.Get("achievements.subtitle"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -148f), TextAnchor.UpperCenter, 24, new Vector2(800f, 40f));
            subtitle.color = MergEraStyle.TextSecondary;

            BuildScrollView(card.transform);
        }

        void BuildScrollView(Transform parent)
        {
            var scrollGo = new GameObject("Scroll");
            scrollGo.transform.SetParent(parent, false);
            var scrollRt = scrollGo.AddComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0.5f, 0.5f);
            scrollRt.anchorMax = new Vector2(0.5f, 0.5f);
            scrollRt.pivot = new Vector2(0.5f, 0.5f);
            scrollRt.sizeDelta = new Vector2(880f, 1180f);
            scrollRt.anchoredPosition = new Vector2(0f, -60f);

            var scrollBgImg = scrollGo.AddComponent<Image>();
            scrollBgImg.color = new Color(0f, 0f, 0f, 0f);
            scrollBgImg.raycastTarget = true;

            scrollRect = scrollGo.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = 30f;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.elasticity = 0.1f;
            scrollRect.inertia = true;

            var viewportGo = new GameObject("Viewport");
            viewportGo.transform.SetParent(scrollGo.transform, false);
            var viewportRt = viewportGo.AddComponent<RectTransform>();
            viewportRt.anchorMin = Vector2.zero;
            viewportRt.anchorMax = Vector2.one;
            viewportRt.pivot = new Vector2(0.5f, 0.5f);
            viewportRt.offsetMin = Vector2.zero;
            viewportRt.offsetMax = Vector2.zero;
            viewportGo.AddComponent<RectMask2D>();

            var contentGo = new GameObject("Content");
            contentGo.transform.SetParent(viewportGo.transform, false);
            var contentRt = contentGo.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(0f, 0f);

            var layout = contentGo.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 20f;
            layout.padding = new RectOffset(0, 0, 10, 10);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = false;
            layout.childControlHeight = false;

            var fitter = contentGo.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = viewportRt;
            scrollRect.content = contentRt;
            cardHost = contentGo.transform;
        }
    }
}
#endif
