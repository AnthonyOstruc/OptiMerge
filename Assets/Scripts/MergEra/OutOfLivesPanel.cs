using System;
using UnityEngine;
using UnityEngine.UI;

namespace MergEra
{
    /// Modal shown when the player tries to start a level with 0 lives.
    /// Three options: watch a rewarded ad for +1, spend gems for a full refill, or close
    /// and wait. Live countdown to the next life is updated every frame.
    public class OutOfLivesPanel : ModalPanel
    {
        public PlayerProfile profile;
        public IAdProvider adProvider;

        Text livesText;
        Text countdownText;
        Text refillButtonLabel;
        Button adButton;
        Button refillButton;

        void Start()
        {
            if (profile == null) profile = PlayerProfile.Instance != null ? PlayerProfile.Instance : FindAnyObjectByType<PlayerProfile>();
            if (adProvider == null) adProvider = MockAdProvider.Get();
            InitializeModal("OutOfLivesPanelCanvas", 1260);
        }

        protected override void OnShow()
        {
            if (profile != null) profile.RefreshLives();
            RefreshUI();
        }

        void Update()
        {
            if (!isOpen) return;
            // Refresh lives in case enough time elapsed while the modal is open.
            if (profile != null)
            {
                profile.RefreshLives();
                if (profile.data.lives >= profile.data.maxLives)
                {
                    Hide();
                    return;
                }
            }
            RefreshUI();
        }

        void RefreshUI()
        {
            if (profile == null) return;
            int lives = profile.data.lives;
            int max = profile.data.maxLives;
            if (livesText != null) livesText.text = $"{lives} / {max}";

            var remaining = profile.TimeUntilNextLife();
            if (countdownText != null)
            {
                if (lives >= max) countdownText.text = MergEraLocale.Get("out_of_lives.all_full");
                else countdownText.text = MergEraLocale.Format("out_of_lives.next_life", FormatRemaining(remaining));
            }

            int cost = profile.data.refillLivesGemCost;
            if (refillButtonLabel != null) refillButtonLabel.text = MergEraLocale.Format("out_of_lives.refill_with_gems", cost);
            if (refillButton != null) refillButton.interactable = profile.data.gems >= cost;

            if (adButton != null) adButton.interactable = adProvider != null && adProvider.IsRewardedAvailable;
        }

        static string FormatRemaining(TimeSpan span)
        {
            if (span.TotalHours >= 1) return $"{(int)span.TotalHours}:{span.Minutes:00}:{span.Seconds:00}";
            return $"{span.Minutes:00}:{span.Seconds:00}";
        }

        void OnAdClicked()
        {
            if (adProvider == null) adProvider = MockAdProvider.Get();
            if (adButton != null) adButton.interactable = false;
            adProvider.ShowRewarded(rewarded =>
            {
                if (!rewarded)
                {
                    Debug.Log("MergEra: ad not completed, no life granted.");
                    RefreshUI();
                    return;
                }
                if (profile != null) profile.GrantLife();
                RefreshUI();
                if (profile != null && profile.data.lives >= profile.data.maxLives) Hide();
            });
        }

        void OnRefillClicked()
        {
            if (profile == null) return;
            if (profile.TryRefillLivesWithGems())
            {
                if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayCoin();
                Hide();
            }
            else
            {
                Debug.Log("MergEra: not enough gems for life refill.");
            }
        }

        void OnCloseClicked()
        {
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            Hide();
        }

        protected override void BuildLayout()
        {
            MergEraUI.BuildBackdrop(root.transform, new Color(0f, 0f, 0f, 0.78f));

            var card = new GameObject("Card");
            card.transform.SetParent(root.transform, false);
            var cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(880, 1080);
            cardRt.anchoredPosition = Vector2.zero;
            var cardBg = card.AddComponent<Image>();
            cardBg.sprite = MergEraUIArt.DragonCard != null ? MergEraUIArt.DragonCard : MergeSprites.RoundedRect(MergEraStyle.CornerCard);
            cardBg.color = MergEraUIArt.DragonCard != null ? Color.white : MergEraStyle.BgSurface;
            cardBg.preserveAspect = false;
            if (MergEraUIArt.DragonCard == null)
                cardBg.type = Image.Type.Sliced;
            card.AddComponent<UIPopIn>();

            // Heart icon (decorative).
            var heart = new GameObject("HeartIcon");
            heart.transform.SetParent(card.transform, false);
            var heartRt = heart.AddComponent<RectTransform>();
            heartRt.anchorMin = new Vector2(0.5f, 1f);
            heartRt.anchorMax = new Vector2(0.5f, 1f);
            heartRt.pivot = new Vector2(0.5f, 1f);
            heartRt.anchoredPosition = new Vector2(0, -70);
            heartRt.sizeDelta = new Vector2(180, 180);
            var heartImg = heart.AddComponent<Image>();
            heartImg.sprite = MergEraUIArt.Heart != null ? MergEraUIArt.Heart : MergeSprites.Circle;
            heartImg.color = MergEraUIArt.Heart != null ? Color.white : MergEraStyle.Danger;
            heartImg.preserveAspect = true;

            var title = MergEraUI.MakeText(card.transform, "Title", MergEraLocale.Get("out_of_lives.title").ToUpperInvariant(),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -280), TextAnchor.UpperCenter, 60, new Vector2(800, 86));
            title.color = MergEraStyle.TextPrimary;
            title.fontStyle = FontStyle.Bold;

            livesText = MergEraUI.MakeText(card.transform, "LivesText", "0 / 5",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -370), TextAnchor.UpperCenter, 40, new Vector2(600, 60));
            livesText.color = MergEraStyle.Danger;
            livesText.fontStyle = FontStyle.Bold;

            countdownText = MergEraUI.MakeText(card.transform, "CountdownText", MergEraLocale.Format("out_of_lives.next_life", "--:--"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -440), TextAnchor.UpperCenter, 30, new Vector2(700, 50));
            countdownText.color = MergEraStyle.TextSecondary;

            adButton = MergEraUI.MakeButton(card.transform, "AdButton", MergEraLocale.Get("out_of_lives.watch_ad_full"),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 380), new Vector2(740, 140), 42,
                MergEraStyle.Success, OnAdClicked);

            refillButton = MergEraUI.MakeButton(card.transform, "RefillButton", MergEraLocale.Format("out_of_lives.refill_with_gems", 50),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 220), new Vector2(740, 130), 38,
                MergEraStyle.Primary, OnRefillClicked);
            refillButtonLabel = refillButton.GetComponentInChildren<Text>();

            MergEraUI.MakeButton(card.transform, "CloseButton", MergEraLocale.Get("out_of_lives.maybe_later"),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 80), new Vector2(740, 110), 32,
                MergEraStyle.BgElevated, OnCloseClicked);
        }
    }
}
