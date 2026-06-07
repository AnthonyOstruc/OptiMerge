using UnityEngine;
using UnityEngine.UI;

namespace MergEra
{
    /// Modal that intercepts the up-swipe before the Chaos Swap actually rolls,
    /// offering Free / Preview-for-gems / Guarantee-for-gems / Close. After a Preview
    /// is paid for, the panel transitions to an Apply-or-Cancel-for-gems sub-state.
    public class ChaosSwapPanel : ModalPanel
    {
        public MergeGameManager game;
        public PlayerProfile profile;

        GameObject choicesPage;
        GameObject previewPage;

        Text gemsText;
        Text gemsTextPreview;
        Text previewOutcomeText;
        Image previewOutcomeBadge;
        Button previewButton;
        Text previewButtonLabel;
        Button guaranteeButton;
        Text guaranteeButtonLabel;
        Button cancelPreviewButton;
        Text cancelPreviewButtonLabel;

        /// Chaos Swap is invoked mid-falling-piece; the game stays running behind the panel.
        protected override bool PausesGame => false;

        void Start()
        {
            if (game == null) game = FindAnyObjectByType<MergeGameManager>();
            if (profile == null) profile = PlayerProfile.Instance != null ? PlayerProfile.Instance : FindAnyObjectByType<PlayerProfile>();

            InitializeModal("ChaosSwapPanelCanvas", 1150);

            if (profile != null) profile.OnGemsChanged += _ => RefreshGemsLabels();
            RefreshGemsLabels();
        }

        protected override void OnShow()
        {
            ShowChoices();
            RefreshGemsLabels();
        }

        void ShowChoices()
        {
            if (choicesPage != null) choicesPage.SetActive(true);
            if (previewPage != null) previewPage.SetActive(false);
            RefreshButtonStates();
        }

        void ShowPreview(MergeGameManager.ChaosSwapOutcome outcome)
        {
            if (choicesPage != null) choicesPage.SetActive(false);
            if (previewPage != null) previewPage.SetActive(true);

            string label;
            Color color;
            switch (outcome)
            {
                case MergeGameManager.ChaosSwapOutcome.Upgrade:
                    label = MergEraLocale.Get("chaos.outcome_upgrade");
                    color = new Color(0.35f, 0.90f, 0.55f);
                    break;
                case MergeGameManager.ChaosSwapOutcome.Downgrade:
                    label = MergEraLocale.Get("chaos.outcome_downgrade");
                    color = new Color(0.95f, 0.65f, 0.30f);
                    break;
                default:
                    label = MergEraLocale.Get("chaos.outcome_penalty");
                    color = new Color(0.85f, 0.35f, 0.35f);
                    break;
            }
            if (previewOutcomeText != null) previewOutcomeText.text = label;
            if (previewOutcomeBadge != null) previewOutcomeBadge.color = color;

            if (cancelPreviewButtonLabel != null && game != null)
                cancelPreviewButtonLabel.text = MergEraLocale.Format("chaos.cancel_format", game.chaosCancelCost);
            if (cancelPreviewButton != null && profile != null)
                cancelPreviewButton.interactable = profile.data.gems >= (game != null ? game.chaosCancelCost : 50);
        }

        void RefreshGemsLabels()
        {
            int g = profile != null ? profile.data.gems : 0;
            if (gemsText != null) gemsText.text = MergEraLocale.Format("chaos.gems_format", g);
            if (gemsTextPreview != null) gemsTextPreview.text = MergEraLocale.Format("chaos.gems_format", g);
            RefreshButtonStates();
        }

        void RefreshButtonStates()
        {
            if (game == null || profile == null) return;
            if (previewButton != null) previewButton.interactable = profile.data.gems >= game.chaosPreviewCost;
            if (guaranteeButton != null) guaranteeButton.interactable = profile.data.gems >= game.chaosGuaranteeCost;
            if (previewButtonLabel != null) previewButtonLabel.text = MergEraLocale.Format("chaos.preview_format", game.chaosPreviewCost);
            if (guaranteeButtonLabel != null) guaranteeButtonLabel.text = MergEraLocale.Format("chaos.guarantee_format", game.chaosGuaranteeCost);
        }

        // ===== Button callbacks =====

        void OnFreeSpin()
        {
            if (game != null) game.ChaosSwapFree();
            Hide();
        }

        void OnPreview()
        {
            if (game == null) return;
            if (game.TryChaosSwapPreview(out var outcome))
            {
                ShowPreview(outcome);
            }
        }

        void OnGuarantee()
        {
            if (game != null) game.TryChaosSwapGuaranteeUpgrade();
            Hide();
        }

        void OnClose()
        {
            if (game != null) game.CancelChaosSwap();
            Hide();
        }

        void OnAcceptPreview()
        {
            if (game != null) game.ChaosSwapAcceptPreview();
            Hide();
        }

        void OnCancelPreview()
        {
            if (game != null) game.TryChaosSwapCancelPreview();
            Hide();
        }

        // ===== UI construction =====

        protected override void BuildLayout()
        {
            MergEraUI.BuildBackdrop(root.transform, new Color(0.30f, 0.16f, 0.08f, 0.50f));

            var card = new GameObject("Card");
            card.transform.SetParent(root.transform, false);
            var cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(900, 1200);
            cardRt.anchoredPosition = Vector2.zero;
            var cardBg = MergEraStyle.SetRoundedBg(card, MergEraStyle.CornerCard, MergEraStyle.BgSurface);
            MergEraStyle.AddShadow(cardBg, 0.24f, -8f);
            card.AddComponent<UIPopIn>();

            BuildChoicesPage(card.transform);
            BuildPreviewPage(card.transform);
        }

        void BuildChoicesPage(Transform parent)
        {
            choicesPage = new GameObject("ChoicesPage");
            choicesPage.transform.SetParent(parent, false);
            var rt = choicesPage.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            MergEraUI.MakeText(choicesPage.transform, "Title", MergEraLocale.Get("chaos.title"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -80), TextAnchor.UpperCenter, 70, new Vector2(800, 100))
                .color = MergEraStyle.TextPrimary;

            MergEraUI.MakeText(choicesPage.transform, "Subtitle", MergEraLocale.Get("chaos.odds_subtitle"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -180), TextAnchor.UpperCenter, 28, new Vector2(800, 60)).color = MergEraStyle.TextSecondary;

            gemsText = MergEraUI.MakeText(choicesPage.transform, "Gems", MergEraLocale.Format("chaos.gems_format", 0),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -240), TextAnchor.UpperCenter, 32, new Vector2(800, 60));
            gemsText.color = MergEraStyle.Gem;

            // Free spin.
            MergEraUI.MakeButton(choicesPage.transform, "FreeBtn", MergEraLocale.Get("chaos.spin_free"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -370), new Vector2(740, 130), 44,
                MergEraStyle.BgElevated, OnFreeSpin);

            // Preview.
            previewButton = MergEraUI.MakeButton(choicesPage.transform, "PreviewBtn", MergEraLocale.Format("chaos.preview_format", 20),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -540), new Vector2(740, 160), 38,
                MergEraStyle.Primary, OnPreview);
            previewButtonLabel = previewButton.GetComponentInChildren<Text>();

            // Guarantee.
            guaranteeButton = MergEraUI.MakeButton(choicesPage.transform, "GuaranteeBtn", MergEraLocale.Format("chaos.guarantee_format", 30),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -730), new Vector2(740, 160), 38,
                MergEraStyle.Success, OnGuarantee);
            guaranteeButtonLabel = guaranteeButton.GetComponentInChildren<Text>();

            // Close (X) — also resumes the paused piece.
            MergEraUI.MakeCloseButton(choicesPage.transform, OnClose);
        }

        void BuildPreviewPage(Transform parent)
        {
            previewPage = new GameObject("PreviewPage");
            previewPage.transform.SetParent(parent, false);
            var rt = previewPage.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            MergEraUI.MakeText(previewPage.transform, "Title", MergEraLocale.Get("chaos.preview_title"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -80), TextAnchor.UpperCenter, 70, new Vector2(800, 100))
                .color = MergEraStyle.TextPrimary;

            MergEraUI.MakeText(previewPage.transform, "Subtitle", MergEraLocale.Get("chaos.preview_subtitle"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -190), TextAnchor.UpperCenter, 32, new Vector2(800, 60)).color = MergEraStyle.TextSecondary;

            previewOutcomeBadge = MakeImage(previewPage.transform, "OutcomeBadge",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, 150), new Vector2(600, 240));

            previewOutcomeText = MergEraUI.MakeText(previewPage.transform, "OutcomeText", "",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, 150), TextAnchor.MiddleCenter, 80, new Vector2(600, 240));
            previewOutcomeText.color = MergEraStyle.TextPrimary;

            gemsTextPreview = MergEraUI.MakeText(previewPage.transform, "Gems", MergEraLocale.Format("chaos.gems_format", 0),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, -50), TextAnchor.MiddleCenter, 32, new Vector2(800, 60));
            gemsTextPreview.color = MergEraStyle.Gem;

            // Apply (free since the player already paid the 20 preview cost).
            MergEraUI.MakeButton(previewPage.transform, "ApplyBtn", "Apply Result",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 300), new Vector2(740, 150), 48,
                MergEraStyle.Success, OnAcceptPreview);

            cancelPreviewButton = MergEraUI.MakeButton(previewPage.transform, "CancelBtn", "Cancel (50 gems)",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 130), new Vector2(740, 140), 40,
                MergEraStyle.Warning, OnCancelPreview);
            cancelPreviewButtonLabel = cancelPreviewButton.GetComponentInChildren<Text>();
        }

        // ===== Generic UI builders =====

        static Image MakeImage(Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = MergeSprites.Square;
            return img;
        }
    }
}
