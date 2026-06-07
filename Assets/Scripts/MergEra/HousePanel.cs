using UnityEngine;
using UnityEngine.UI;

namespace MergEra
{
    /// Full-screen modal that lets the player spend coins to upgrade the house.
    /// Hidden by default; toggle with Show() / Hide() from HUD.
    public class HousePanel : ModalPanel
    {
        public PlayerProfile profile;

        // Visuals that get re-coloured / re-labelled on every refresh.
        Image houseBody;
        Image houseRoof;
        Text stageTitle;
        Text stageSubtitle;
        Text coinsText;
        Text upgradeCostText;
        Text upgradeButtonLabel;
        Button upgradeButton;
        Text feedbackText;

        /// House upgrades happen mid-session over a HUD button; the game shouldn't freeze
        /// behind the panel.
        protected override bool PausesGame => false;

        void Start()
        {
            if (profile == null) profile = PlayerProfile.Instance != null ? PlayerProfile.Instance : FindAnyObjectByType<PlayerProfile>();
            InitializeModal("HousePanelCanvas", 1100);
            if (profile != null)
            {
                profile.OnCoinsChanged += _ => Refresh();
                profile.OnHouseStageChanged += _ => Refresh();
            }
            Refresh();
        }

        protected override void OnShow() => Refresh();

        protected override void OnHide()
        {
            if (feedbackText != null) feedbackText.text = string.Empty;
        }

        protected override void BuildLayout()
        {
            MergEraUI.BuildBackdrop(root.transform, new Color(0.30f, 0.16f, 0.08f, 0.50f), Hide);

            var card = new GameObject("Card");
            card.transform.SetParent(root.transform, false);
            var cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(900, 1300);
            cardRt.anchoredPosition = Vector2.zero;
            var cardBg = card.AddComponent<Image>();
            cardBg.sprite = MergEraUIArt.DragonCardTall != null ? MergEraUIArt.DragonCardTall : MergeSprites.RoundedRect(MergEraStyle.CornerCard);
            cardBg.color = MergEraUIArt.DragonCardTall != null ? Color.white : MergEraStyle.BgSurface;
            cardBg.preserveAspect = false;
            if (MergEraUIArt.DragonCardTall == null)
                cardBg.type = Image.Type.Sliced;
            MergEraStyle.AddShadow(cardBg, 0.24f, -8f);
            card.AddComponent<UIPopIn>();

            MergEraUI.MakeCloseButton(card.transform, Hide);

            MergEraUI.MakeText(card.transform, "Title", MergEraLocale.Get("house.title"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -60), TextAnchor.UpperCenter, 56, new Vector2(800, 80))
                .color = MergEraStyle.TextPrimary;

            stageTitle = MergEraUI.MakeText(card.transform, "StageTitle", "",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -150), TextAnchor.UpperCenter, 44, new Vector2(800, 70));
            stageTitle.color = MergEraStyle.TextPrimary;

            stageSubtitle = MergEraUI.MakeText(card.transform, "StageSubtitle", "",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -220), TextAnchor.UpperCenter, 28, new Vector2(800, 50));
            stageSubtitle.color = MergEraStyle.TextMuted;

            BuildHouseVisualization(card.transform);

            coinsText = MergEraUI.MakeText(card.transform, "Coins", MergEraLocale.Format("house.coins_format", 0),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(40, 270), TextAnchor.LowerLeft, 36, new Vector2(500, 60));
            coinsText.color = MergEraStyle.TextPrimary;

            upgradeCostText = MergEraUI.MakeText(card.transform, "Cost", "",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-40, 270), TextAnchor.LowerRight, 36, new Vector2(500, 60));
            upgradeCostText.color = MergEraStyle.TextPrimary;

            upgradeButton = MergEraUI.MakeButton(card.transform, "UpgradeBtn", MergEraLocale.Get("house.upgrade"),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 90), new Vector2(700, 140), 52,
                MergEraStyle.Success, OnUpgradeClicked);
            upgradeButtonLabel = upgradeButton.GetComponentInChildren<Text>();

            feedbackText = MergEraUI.MakeText(card.transform, "Feedback", "",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 40), TextAnchor.LowerCenter, 30, new Vector2(800, 60));
            feedbackText.color = new Color(1f, 0.6f, 0.5f);
        }

        void BuildHouseVisualization(Transform parent)
        {
            var houseFrame = new GameObject("HouseFrame");
            houseFrame.transform.SetParent(parent, false);
            var hfRt = houseFrame.AddComponent<RectTransform>();
            hfRt.anchorMin = new Vector2(0.5f, 0.5f);
            hfRt.anchorMax = new Vector2(0.5f, 0.5f);
            hfRt.pivot = new Vector2(0.5f, 0.5f);
            hfRt.sizeDelta = new Vector2(600, 600);
            hfRt.anchoredPosition = new Vector2(0, 30);

            var glow = new GameObject("LairGlow");
            glow.transform.SetParent(houseFrame.transform, false);
            var glowRt = glow.AddComponent<RectTransform>();
            glowRt.anchorMin = new Vector2(0.5f, 0.5f);
            glowRt.anchorMax = new Vector2(0.5f, 0.5f);
            glowRt.pivot = new Vector2(0.5f, 0.5f);
            glowRt.anchoredPosition = new Vector2(0f, -10f);
            glowRt.sizeDelta = new Vector2(470f, 470f);
            var glowImg = MergEraStyle.SetRoundedBg(glow, MergEraStyle.CornerCard, MergEraStyle.Gold.With(0.10f));
            glowImg.raycastTarget = false;

            houseBody = BuildHousePart(houseFrame.transform, "LairArt", new Vector2(0, 0), new Vector2(470, 470));
            houseBody.sprite = MergEraUIArt.HouseStageSprite(0) != null ? MergEraUIArt.HouseStageSprite(0) : (MergEraUIArt.Lair != null ? MergEraUIArt.Lair : MergeSprites.Square);
            houseBody.preserveAspect = true;
            houseBody.color = Color.white;
            houseRoof = null;
        }

        static Image BuildHousePart(Transform parent, string name, Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = MergeSprites.Square;
            img.color = Color.white;
            return img;
        }

        void OnUpgradeClicked()
        {
            if (profile == null) return;
            var next = HouseEvolution.GetNext(profile.data.houseStage);
            if (next == null)
            {
                Flash(MergEraLocale.Get("house.final_stage"));
                return;
            }
            if (profile.data.coins < next.upgradeCost)
            {
                Flash(MergEraLocale.Format("house.need_more_coins_format", next.upgradeCost - profile.data.coins));
                return;
            }
            if (profile.TryUpgradeHouse())
            {
                Flash(MergEraLocale.Format("house.upgraded_to_format", HouseEvolution.DisplayName(profile.data.houseStage)));
            }
        }

        void Refresh()
        {
            if (profile == null) return;
            var current = HouseEvolution.Get(profile.data.houseStage);
            var next = HouseEvolution.GetNext(profile.data.houseStage);

            if (stageTitle != null) stageTitle.text = HouseEvolution.DisplayName(profile.data.houseStage);
            if (stageSubtitle != null) stageSubtitle.text = MergEraLocale.Format("house.stage_format", profile.data.houseStage, HouseEvolution.MaxStage);
            if (houseBody != null)
            {
                var stageSprite = MergEraUIArt.HouseStageSprite(profile.data.houseStage);
                if (stageSprite != null || MergEraUIArt.Lair != null)
                {
                    houseBody.sprite = stageSprite != null ? stageSprite : MergEraUIArt.Lair;
                    houseBody.color = Color.white;
                    houseBody.preserveAspect = true;
                }
                else houseBody.color = current.bodyColor;
            }
            if (houseRoof != null) houseRoof.color = current.roofColor;
            if (coinsText != null) coinsText.text = MergEraLocale.Format("house.coins_format", profile.data.coins.ToString("N0"));

            if (next == null)
            {
                if (upgradeCostText != null) upgradeCostText.text = MergEraLocale.Get("house.max_cost");
                if (upgradeButtonLabel != null) upgradeButtonLabel.text = MergEraLocale.Get("house.max_stage");
                if (upgradeButton != null)
                {
                    MergEraStyle.ReStyleButton(upgradeButton, MergEraStyle.BgElevated);
                    upgradeButton.interactable = false;
                }
            }
            else
            {
                if (upgradeCostText != null) upgradeCostText.text = MergEraLocale.Format("house.next_cost_format", next.upgradeCost.ToString("N0"));
                if (upgradeButtonLabel != null) upgradeButtonLabel.text = MergEraLocale.Format("house.upgrade_to_format", HouseEvolution.DisplayName(profile.data.houseStage + 1));
                bool affordable = profile.data.coins >= next.upgradeCost;
                if (upgradeButton != null)
                {
                    MergEraStyle.ReStyleButton(upgradeButton, affordable ? MergEraStyle.Success : MergEraStyle.BgElevated);
                    upgradeButton.interactable = true;
                }
            }
        }

        void Flash(string msg)
        {
            if (feedbackText != null) feedbackText.text = msg;
        }
    }
}
