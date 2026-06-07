using UnityEngine;
using UnityEngine.UI;

namespace MergEra
{
    /// Modal that shows the 7-day daily reward cycle. Past days are checked off, today is
    /// highlighted, future days are dimmed. Player taps CLAIM to collect today's reward.
    /// Pauses the game while open so the player sees the reward animation.
    public class DailyRewardPanel : ModalPanel
    {
        public PlayerProfile profile;

        Transform grid;
        Button claimButton;
        Text claimLabel;
        Text feedbackText;

        void Start()
        {
            if (profile == null) profile = PlayerProfile.Instance != null ? PlayerProfile.Instance : FindAnyObjectByType<PlayerProfile>();
            InitializeModal("DailyRewardPanelCanvas", 1280);
        }

        protected override void OnShow() => Refresh();

        void Refresh()
        {
            if (profile == null || grid == null) return;

            int pendingDay = profile.GetPendingStreakDay();
            int lastClaimedDay = profile.IsDailyRewardAvailable() ? pendingDay - 1 : pendingDay;
            bool available = profile.IsDailyRewardAvailable();

            for (int i = grid.childCount - 1; i >= 0; i--)
            {
                var child = grid.GetChild(i);
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }

            // Lay out 7 cards: rows of 4 + 3, with day 7 widened (it's the BIG reward).
            for (int day = 1; day <= DailyRewards.CycleLength; day++)
                BuildDayCard(grid, DailyRewards.For(day), day, pendingDay, lastClaimedDay, available);

            if (claimLabel != null)
            {
                var reward = profile.PeekTodaysReward();
                claimLabel.text = available ? $"CLAIM  Day {pendingDay}" : "Come back tomorrow";
            }
            if (claimButton != null) claimButton.interactable = available;

            if (feedbackText != null) feedbackText.text = "";
        }

        void OnClaimClicked()
        {
            if (profile == null) return;
            var reward = profile.ClaimDailyReward();
            if (reward == null) return;
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayCoin();
            if (feedbackText != null) feedbackText.text = $"+{FormatReward(reward)}";
            Refresh();
        }

        static string FormatReward(DailyReward r)
        {
            string parts = "";
            if (r.coins > 0) parts += MergEraLocale.Format("daily.reward_coins_format", r.coins);
            if (r.gems > 0) parts += (parts.Length > 0 ? " · " : "") + MergEraLocale.Format("daily.reward_gems_format", r.gems);
            if (r.fullLifeRefill) parts += (parts.Length > 0 ? " · " : "") + MergEraLocale.Get("daily.reward_lives_refill");
            else if (r.lives > 0) parts += (parts.Length > 0 ? " · " : "") + MergEraLocale.Format("daily.reward_lives_format", r.lives);
            return parts;
        }

        void OnCloseClicked()
        {
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            Hide();
        }

        // ===== UI build =====

        protected override void BuildLayout()
        {
            MergEraUI.BuildBackdrop(root.transform, new Color(0f, 0f, 0f, 0.78f));

            var card = new GameObject("Card");
            card.transform.SetParent(root.transform, false);
            var cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(940, 1500);
            cardRt.anchoredPosition = Vector2.zero;
            MergEraStyle.SetRoundedBg(card, MergEraStyle.CornerCard, MergEraStyle.BgSurface);
            card.AddComponent<UIPopIn>();

            // Close (X).
            MergEraUI.MakeCloseButton(card.transform, OnCloseClicked);

            // Title.
            var title = MergEraUI.MakeText(card.transform, "Title", MergEraLocale.Get("daily.title"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -70), TextAnchor.UpperCenter, 60, new Vector2(800, 86));
            title.color = MergEraStyle.Gold;
            title.fontStyle = FontStyle.Bold;
            MergEraStyle.AddShadow(title);

            var subtitle = MergEraUI.MakeText(card.transform, "Subtitle", MergEraLocale.Get("daily.subtitle"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -158), TextAnchor.UpperCenter, 26, new Vector2(800, 40));
            subtitle.color = MergEraStyle.TextSecondary;

            // Grid container for the 7 day cards.
            var gridGo = new GameObject("DayGrid");
            gridGo.transform.SetParent(card.transform, false);
            var gridRt = gridGo.AddComponent<RectTransform>();
            gridRt.anchorMin = new Vector2(0.5f, 1f);
            gridRt.anchorMax = new Vector2(0.5f, 1f);
            gridRt.pivot = new Vector2(0.5f, 1f);
            gridRt.anchoredPosition = new Vector2(0, -220);
            gridRt.sizeDelta = new Vector2(860, 950);
            grid = gridGo.transform;

            feedbackText = MergEraUI.MakeText(card.transform, "FeedbackText", "",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 230), TextAnchor.LowerCenter, 28, new Vector2(800, 36));
            feedbackText.color = MergEraStyle.Gold;
            feedbackText.fontStyle = FontStyle.Bold;

            claimButton = MergEraUI.MakeButton(card.transform, "ClaimButton", MergEraLocale.Get("daily.claim"),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 90), new Vector2(740, 140), 50,
                MergEraStyle.Success, OnClaimClicked);
            claimLabel = claimButton.GetComponentInChildren<Text>();
        }

        void BuildDayCard(Transform parent, DailyReward reward, int day, int pendingDay, int lastClaimedDay, bool isAvailable)
        {
            bool isToday = day == pendingDay && isAvailable;
            bool isClaimed = day <= lastClaimedDay;
            bool isFuture = !isToday && !isClaimed;

            // Layout: 4 cards in the top row, 3 cards in the bottom row.
            // Day 7 (the BIG reward) spans the rightmost column visually wider.
            float cardWidth = 198f;
            float cardHeight = 220f;
            float gap = 16f;
            int col, row;
            float cellWidth = cardWidth;

            if (day <= 4)
            {
                col = day - 1;
                row = 0;
            }
            else
            {
                col = day - 5;
                row = 1;
            }
            if (day == 7) cellWidth = cardWidth * 1.5f + gap * 0.5f;

            float topRowTotal = 4 * cardWidth + 3 * gap;
            float bottomRowTotal = 2 * cardWidth + (cellWidth) + 2 * gap;
            float rowTotal = row == 0 ? topRowTotal : bottomRowTotal;
            float startX = -rowTotal * 0.5f;
            float xPos = startX;
            if (row == 0)
            {
                xPos += col * (cardWidth + gap);
            }
            else
            {
                xPos += col * (cardWidth + gap);
            }
            float yPos = -row * (cardHeight + gap);

            var go = new GameObject($"Day_{day}");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(xPos + parent.GetComponent<RectTransform>().sizeDelta.x * 0.5f, yPos);
            rt.sizeDelta = new Vector2(cellWidth, cardHeight);

            Color cardBg;
            if (isClaimed) cardBg = MergEraStyle.Success.With(0.35f);
            else if (isToday) cardBg = reward.isBig ? MergEraStyle.Gold : MergEraStyle.Primary;
            else cardBg = MergEraStyle.BgElevated.With(0.7f);

            var bg = MergEraStyle.SetRoundedBg(go, MergEraStyle.CornerButton, cardBg);
            MergEraStyle.AddShadow(bg, isToday ? 0.30f : 0.16f, -4f);
            bg.raycastTarget = false;

            // Day label at the top.
            var dayLabel = MergEraUI.MakeText(go.transform, "DayLabel", reward.title,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -12f), TextAnchor.UpperCenter, reward.isBig ? 26 : 22,
                new Vector2(cellWidth - 12f, 36f));
            dayLabel.color = isToday ? MergEraStyle.ButtonText(cardBg) : MergEraStyle.TextPrimary;
            dayLabel.fontStyle = FontStyle.Bold;

            // Status badge (CLAIMED / TODAY / locked).
            string status;
            Color statusColor;
            if (isClaimed) { status = MergEraLocale.Get("daily.card_claimed"); statusColor = MergEraStyle.Success; }
            else if (isToday) { status = MergEraLocale.Get("daily.card_today"); statusColor = MergEraStyle.Warning; }
            else { status = MergEraLocale.Format("daily.card_day_format", day); statusColor = MergEraStyle.TextMuted; }

            var statusLabel = MergEraUI.MakeText(go.transform, "StatusLabel", status,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 12f), TextAnchor.LowerCenter, 22,
                new Vector2(cellWidth - 12f, 28f));
            statusLabel.color = statusColor;
            statusLabel.fontStyle = FontStyle.Bold;

            // Reward summary text in the middle of the card.
            string summary = FormatRewardCard(reward);
            var summaryLabel = MergEraUI.MakeText(go.transform, "Summary", summary,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 0f), TextAnchor.MiddleCenter, reward.isBig ? 28 : 22,
                new Vector2(cellWidth - 16f, cardHeight - 90f));
            summaryLabel.color = isToday ? MergEraStyle.ButtonText(cardBg) :
                                 isFuture ? MergEraStyle.TextMuted : MergEraStyle.TextPrimary;
            summaryLabel.fontStyle = FontStyle.Bold;
        }

        static string FormatRewardCard(DailyReward r)
        {
            // Compact summary: one line per resource.
            string s = "";
            if (r.coins > 0) s += $"{r.coins:N0}\nCOINS\n";
            if (r.gems > 0) s += $"+{r.gems} GEMS\n";
            if (r.fullLifeRefill) s += "FULL LIVES";
            else if (r.lives > 0) s += $"+{r.lives} LIFE";
            return s.TrimEnd();
        }
    }
}
