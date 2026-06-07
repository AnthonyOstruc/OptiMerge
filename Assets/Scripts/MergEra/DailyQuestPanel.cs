using UnityEngine;
using UnityEngine.UI;

namespace MergEra
{
    /// Modal showing today's three quests. Each card has a progress bar, a reward summary,
    /// and a CLAIM button that activates once the quest is complete.
    public class DailyQuestPanel : ModalPanel
    {
        public PlayerProfile profile;

        Transform cardHost;
        Text headerText;

        void Start()
        {
            if (profile == null) profile = PlayerProfile.Instance != null ? PlayerProfile.Instance : FindAnyObjectByType<PlayerProfile>();
            InitializeModal("DailyQuestCanvas", 1290);
            if (profile != null) profile.OnDailyQuestsChanged += HandleQuestsChanged;
        }

        void OnDestroy()
        {
            if (profile != null) profile.OnDailyQuestsChanged -= HandleQuestsChanged;
        }

        void HandleQuestsChanged()
        {
            if (isOpen) Refresh();
        }

        protected override void OnShow()
        {
            if (profile != null) profile.RefreshDailyQuests();
            Refresh();
        }

        void Refresh()
        {
            if (cardHost == null) return;
            for (int i = cardHost.childCount - 1; i >= 0; i--)
            {
                var child = cardHost.GetChild(i);
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
            if (profile == null) return;

            for (int slot = 0; slot < DailyQuests.ActiveSlotCount; slot++)
                BuildQuestCard(slot);
        }

        void BuildQuestCard(int slot)
        {
            var def = DailyQuests.Find(profile.data.activeQuestIds != null && slot < profile.data.activeQuestIds.Length ? profile.data.activeQuestIds[slot] : null);
            if (def == null) return;

            int progress = slot < profile.data.activeQuestProgress.Length ? profile.data.activeQuestProgress[slot] : 0;
            bool complete = progress >= def.target;
            bool claimed = slot < profile.data.activeQuestClaimed.Length && profile.data.activeQuestClaimed[slot];

            var card = new GameObject($"Quest_{slot}");
            card.transform.SetParent(cardHost, false);
            var rt = card.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(820f, 200f);

            Color bg = claimed
                ? MergEraStyle.Success.With(0.28f)
                : complete ? MergEraStyle.Gold.With(0.30f) : MergEraStyle.BgElevated.With(0.92f);
            var bgImg = MergEraStyle.SetRoundedBg(card, MergEraStyle.CornerButton, bg);
            MergEraStyle.AddShadow(bgImg, 0.16f, -3f);
            bgImg.raycastTarget = false;

            // Description text — top-left aligned, supports {0} (current) and {1} (target).
            string desc = LocalizedDescription(def, Mathf.Min(progress, def.target));
            var descText = MergEraUI.MakeText(card.transform, "Desc", desc,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -20f), TextAnchor.UpperLeft, 28,
                new Vector2(-220f, 50f));
            descText.color = MergEraStyle.TextPrimary;
            descText.fontStyle = FontStyle.Bold;

            BuildProgressBar(card.transform, def.target > 0 ? Mathf.Clamp01((float)progress / def.target) : 0f, complete);

            // Reward summary, bottom-left.
            var rewardText = MergEraUI.MakeText(card.transform, "Reward", RewardFormatter.Format(def),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(28f, 22f), TextAnchor.LowerLeft, 26,
                new Vector2(420f, 44f));
            rewardText.color = MergEraStyle.Gold;
            rewardText.fontStyle = FontStyle.Bold;

            // Claim button on the right side.
            string label;
            Color btnColor;
            bool interactable;
            if (claimed) { label = MergEraLocale.Get("quest.claimed"); btnColor = MergEraStyle.BgPlayfield; interactable = false; }
            else if (complete) { label = MergEraLocale.Get("quest.claim"); btnColor = MergEraStyle.Success; interactable = true; }
            else { label = MergEraLocale.Get("quest.in_progress"); btnColor = MergEraStyle.BgPlayfield; interactable = false; }

            int capturedSlot = slot;
            var btn = MergEraUI.MakeButton(card.transform, "Claim", label,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-22f, 22f), new Vector2(220f, 64f), 24, btnColor,
                () => OnClaimClicked(capturedSlot));
            btn.interactable = interactable;
            if (complete && !claimed) btn.gameObject.AddComponent<UIPulse>();
        }

        /// Quest descriptions are templated by tracker type — all "win N levels" quests share the
        /// same locale string. Falls back to the definition's English `description` if the key is
        /// missing (defensive in case a new tracker type is added).
        static string LocalizedDescription(DailyQuestDef def, int current)
        {
            string key;
            switch (def.trackerKey)
            {
                case QuestTracker.LevelsWon:     key = "quest.win_format"; break;
                case QuestTracker.TotalMerges:   key = "quest.merge_format"; break;
                case QuestTracker.BestCombo:     key = "quest.combo_format"; break;
                case QuestTracker.ThreeStarWins: key = "quest.three_star"; break;
                case QuestTracker.CoinsEarned:   key = "quest.earn_format"; break;
                default: return string.Format(def.description, current, def.target);
            }
            string template = MergEraLocale.Get(key);
            if (template == key) return string.Format(def.description, current, def.target);
            try { return string.Format(template, current, def.target); }
            catch (System.FormatException) { return template; }
        }

        static void BuildProgressBar(Transform parent, float fraction, bool complete)
        {
            var trackGo = new GameObject("Track");
            trackGo.transform.SetParent(parent, false);
            var trackRt = trackGo.AddComponent<RectTransform>();
            trackRt.anchorMin = new Vector2(0f, 0.5f);
            trackRt.anchorMax = new Vector2(1f, 0.5f);
            trackRt.pivot = new Vector2(0.5f, 0.5f);
            trackRt.offsetMin = new Vector2(28f, -16f);
            trackRt.offsetMax = new Vector2(-28f, 16f);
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
            var fillImg = MergEraStyle.SetRoundedBg(fillGo, MergEraStyle.CornerPill, complete ? MergEraStyle.Gold : MergEraStyle.Primary);
            fillImg.raycastTarget = false;
        }

        void OnClaimClicked(int slot)
        {
            if (profile == null) return;
            profile.TryClaimQuest(slot);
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
            cardRt.sizeDelta = new Vector2(940, 1200);
            cardRt.anchoredPosition = Vector2.zero;
            MergEraStyle.SetRoundedBg(card, MergEraStyle.CornerCard, MergEraStyle.BgSurface);
            card.AddComponent<UIPopIn>();

            MergEraUI.MakeCloseButton(card.transform, OnCloseClicked);

            headerText = MergEraUI.MakeText(card.transform, "Header", MergEraLocale.Get("quests.header"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -68), TextAnchor.UpperCenter, 56, new Vector2(800, 80));
            headerText.color = MergEraStyle.Gold;
            headerText.fontStyle = FontStyle.Bold;
            MergEraStyle.AddShadow(headerText);

            var subtitle = MergEraUI.MakeText(card.transform, "Subtitle", MergEraLocale.Get("quests.subtitle"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -148), TextAnchor.UpperCenter, 24, new Vector2(800, 40));
            subtitle.color = MergEraStyle.TextSecondary;

            var stack = new GameObject("CardStack");
            stack.transform.SetParent(card.transform, false);
            var stackRt = stack.AddComponent<RectTransform>();
            stackRt.anchorMin = new Vector2(0.5f, 1f);
            stackRt.anchorMax = new Vector2(0.5f, 1f);
            stackRt.pivot = new Vector2(0.5f, 1f);
            stackRt.anchoredPosition = new Vector2(0, -210);
            stackRt.sizeDelta = new Vector2(880, 800);
            var layout = stack.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 20f;
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            cardHost = stack.transform;
        }
    }
}
