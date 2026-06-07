using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MergEra
{
    /// Full-screen celebratory banner shown the first time the player unlocks a new era.
    /// Bright era-tinted background, "NEW ERA UNLOCKED" caption, big era name, description,
    /// scattered confetti dots, and a CONTINUE button.
    public class EraTransitionPanel : ModalPanel
    {
        public PlayerProfile profile;

        // Dragon-creature backdrops (ember nests -> elder citadel).
        static readonly Color[] EraTints =
        {
            new Color(0.86f, 0.35f, 0.15f, 1f), // Dragon Hatchery
            new Color(0.47f, 0.62f, 0.35f, 1f), // Wyvern Ruins
            new Color(0.46f, 0.78f, 0.94f, 1f), // Frost Beast Peaks
            new Color(0.27f, 0.58f, 0.34f, 1f), // Hydra Swamp
            new Color(0.58f, 0.38f, 0.92f, 1f), // Elder Dragon Citadel
        };

        Image backdrop;
        Image badgeImg;
        Text eraNameText;
        Text eraDescText;
        Text captionText;
        Text continueLabel;
        Transform confettiHost;

        int pendingEra;

        void Start()
        {
            if (profile == null) profile = PlayerProfile.Instance != null ? PlayerProfile.Instance : FindAnyObjectByType<PlayerProfile>();
            // Above every other in-game panel so the celebration always wins.
            InitializeModal("EraTransitionPanelCanvas", 1400);

            if (profile != null) profile.OnNewEraReached += HandleNewEraReached;
        }

        void OnDestroy()
        {
            if (profile != null) profile.OnNewEraReached -= HandleNewEraReached;
        }

        void HandleNewEraReached(int eraIndex)
        {
            Show(eraIndex);
        }

        public void Show(int eraIndex)
        {
            pendingEra = Mathf.Clamp(eraIndex, 0, MergEraLevelCatalog.EraCount - 1);
            base.Show();
        }

        protected override void OnShow()
        {
            Refresh();
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayLevelUp();
        }

        void Refresh()
        {
            var tint = EraTints[pendingEra];
            if (backdrop != null) backdrop.color = MergEraStyle.Lerp(tint, Color.black, 0.55f).With(0.92f);
            if (badgeImg != null) badgeImg.color = tint;
            if (eraNameText != null) eraNameText.text = MergEraLevelCatalog.EraNames[pendingEra].ToUpperInvariant();
            if (eraDescText != null) eraDescText.text = MergEraLevelCatalog.EraDescriptions[pendingEra];

            if (captionText != null) captionText.text = MergEraLocale.Format("era_transition.unlocked_format", pendingEra + 1);

            ScatterConfetti(tint);
        }

        void OnContinueClicked()
        {
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            Hide();
        }

        // ===== UI build =====

        protected override void BuildLayout()
        {
            // Full-screen tinted backdrop (color set per era in Refresh). Tap anywhere → continue.
            backdrop = MergEraUI.BuildBackdrop(root.transform, new Color(0f, 0f, 0f, 0.9f), OnContinueClicked);

            // Confetti host so we can clear and re-scatter on each Show.
            var confettiGo = new GameObject("Confetti");
            confettiGo.transform.SetParent(root.transform, false);
            var confettiRt = confettiGo.AddComponent<RectTransform>();
            confettiRt.anchorMin = Vector2.zero;
            confettiRt.anchorMax = Vector2.one;
            confettiRt.offsetMin = Vector2.zero;
            confettiRt.offsetMax = Vector2.zero;
            confettiHost = confettiGo.transform;
            var confettiBlocker = confettiGo.AddComponent<Image>();
            confettiBlocker.color = new Color(0f, 0f, 0f, 0f);
            confettiBlocker.raycastTarget = false;

            // Card — central content stack.
            var card = new GameObject("CardStack");
            card.transform.SetParent(root.transform, false);
            var cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.anchoredPosition = Vector2.zero;
            cardRt.sizeDelta = new Vector2(900, 1100);
            card.AddComponent<UIPopIn>();

            captionText = MergEraUI.MakeText(card.transform, "Caption", MergEraLocale.Get("era_transition.new_era_unlocked"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -40), TextAnchor.UpperCenter, 36, new Vector2(800, 60));
            captionText.color = Color.white.With(0.85f);
            captionText.fontStyle = FontStyle.Bold;
            MergEraStyle.AddShadow(captionText, 0.55f);

            // Big circular era badge.
            var badgeGo = new GameObject("Badge");
            badgeGo.transform.SetParent(card.transform, false);
            var badgeRt = badgeGo.AddComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0.5f, 1f);
            badgeRt.anchorMax = new Vector2(0.5f, 1f);
            badgeRt.pivot = new Vector2(0.5f, 1f);
            badgeRt.anchoredPosition = new Vector2(0, -130);
            badgeRt.sizeDelta = new Vector2(360, 360);
            badgeImg = badgeGo.AddComponent<Image>();
            badgeImg.sprite = MergeSprites.Circle;
            badgeImg.color = Color.white;
            badgeImg.raycastTarget = false;
            badgeGo.AddComponent<UIPulse>();

            // Era name (big).
            eraNameText = MergEraUI.MakeText(card.transform, "EraName", "",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -540), TextAnchor.UpperCenter, 88, new Vector2(900, 110));
            eraNameText.color = Color.white;
            eraNameText.fontStyle = FontStyle.Bold;
            MergEraStyle.AddShadow(eraNameText, 0.65f, -4f);

            // Description.
            eraDescText = MergEraUI.MakeText(card.transform, "EraDescription", "",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -680), TextAnchor.UpperCenter, 28, new Vector2(820, 140));
            eraDescText.color = Color.white.With(0.88f);

            // Continue button.
            var btn = MergEraUI.MakeButton(card.transform, "ContinueBtn", MergEraLocale.Get("era_transition.continue"),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 80), new Vector2(740, 160), 56,
                MergEraStyle.Success, OnContinueClicked);
            continueLabel = btn.GetComponentInChildren<Text>();
            btn.gameObject.AddComponent<UIPulse>();
        }

        void ScatterConfetti(Color baseTint)
        {
            if (confettiHost == null) return;

            for (int i = confettiHost.childCount - 1; i >= 0; i--)
            {
                var child = confettiHost.GetChild(i);
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }

            var colors = new List<Color>
            {
                MergEraStyle.Gold,
                MergEraStyle.Success,
                MergEraStyle.Primary,
                MergEraStyle.Accent,
                baseTint,
                Color.white,
            };

            const int count = 36;
            for (int i = 0; i < count; i++)
            {
                var dot = new GameObject($"Confetti_{i}");
                dot.transform.SetParent(confettiHost, false);
                var rt = dot.AddComponent<RectTransform>();
                float anchorX = Random.value;
                float anchorY = Random.value;
                rt.anchorMin = new Vector2(anchorX, anchorY);
                rt.anchorMax = new Vector2(anchorX, anchorY);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                float size = Random.Range(16f, 38f);
                rt.sizeDelta = new Vector2(size, size);
                rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                var img = dot.AddComponent<Image>();
                // Mix of circles and rounded squares for variety.
                img.sprite = (i % 3 == 0) ? MergeSprites.RoundedRect(6) : MergeSprites.Circle;
                if (img.sprite != MergeSprites.Circle) img.type = Image.Type.Sliced;
                img.color = colors[Random.Range(0, colors.Count)].With(Random.Range(0.75f, 1f));
                img.raycastTarget = false;
            }
        }
    }
}
