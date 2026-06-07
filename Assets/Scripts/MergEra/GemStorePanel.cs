using UnityEngine;
using UnityEngine.UI;

namespace MergEra
{
    /// Lists the gem packs and routes purchases through IIapProvider. The mock provider
    /// auto-succeeds, so a buy click immediately credits the gems and shows feedback.
    public class GemStorePanel : ModalPanel
    {
        public PlayerProfile profile;
        public IIapProvider iap;

        Text balanceText;
        Text feedbackText;

        /// Store is opened mid-session and doesn't freeze gameplay.
        protected override bool PausesGame => false;

        void Start()
        {
            if (profile == null) profile = PlayerProfile.Instance != null ? PlayerProfile.Instance : FindAnyObjectByType<PlayerProfile>();
            if (iap == null) iap = MockIapProvider.Get();
            InitializeModal("GemStorePanelCanvas", 1170);

            if (profile != null) profile.OnGemsChanged += _ => RefreshBalance();
            RefreshBalance();
        }

        protected override void OnShow()
        {
            if (feedbackText != null) feedbackText.text = string.Empty;
            RefreshBalance();
        }

        void RefreshBalance()
        {
            if (balanceText == null) return;
            int g = profile != null ? profile.data.gems : 0;
            balanceText.text = MergEraLocale.Format("gem_store.balance_format", g.ToString("N0"));
        }

        void OnBuy(GemPack pack)
        {
            if (iap == null) return;
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            iap.Purchase(pack.productId, result =>
            {
                if (result == PurchaseResult.Success)
                {
                    if (profile != null) profile.GrantGems(pack.gems);
                    if (feedbackText != null) feedbackText.text = MergEraLocale.Format("gem_store.gems_added_format", pack.gems.ToString("N0"));
                    if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayCoin();
                }
                else
                {
                    if (feedbackText != null) feedbackText.text = MergEraLocale.Get("gem_store.purchase_failed");
                }
            });
        }

        protected override void BuildLayout()
        {
            MergEraUI.BuildBackdrop(root.transform, new Color(0.30f, 0.16f, 0.08f, 0.54f), Hide);

            var card = new GameObject("Card");
            card.transform.SetParent(root.transform, false);
            var cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(980, 1880);
            cardRt.anchoredPosition = Vector2.zero;
            var cardBg = MergEraStyle.SetRoundedBg(card, MergEraStyle.CornerCard, MergEraStyle.BgSurface);
            MergEraStyle.AddShadow(cardBg, 0.24f, -8f);
            card.AddComponent<UIPopIn>();

            MergEraUI.MakeText(card.transform, "Title", MergEraLocale.Get("gem_store.title"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -60), TextAnchor.UpperCenter, 70, new Vector2(800, 100))
                .color = MergEraStyle.TextPrimary;

            balanceText = MergEraUI.MakeText(card.transform, "Balance", MergEraLocale.Format("gem_store.balance_format", 0),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -160), TextAnchor.UpperCenter, 32, new Vector2(800, 60));
            balanceText.color = MergEraStyle.Gem;

            MergEraUI.MakeCloseButton(card.transform, Hide);

            feedbackText = MergEraUI.MakeText(card.transform, "Feedback", "",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 30), TextAnchor.LowerCenter, 28, new Vector2(900, 50));
            feedbackText.color = MergEraStyle.SuccessDark;

            // Gem pack rows.
            const float gemRowHeight = 138f;
            const float rowSpacing = 12f;
            float topPadding = 230f;
            for (int i = 0; i < GemPacks.All.Length; i++)
            {
                var pack = GemPacks.All[i];
                float y = -topPadding - i * (gemRowHeight + rowSpacing);
                BuildPackRow(card.transform, pack, y, gemRowHeight);
            }

            // Section divider + Booster Packs section below the gems.
            float boosterSectionTop = -topPadding - GemPacks.All.Length * (gemRowHeight + rowSpacing) - 20f;
            var sectionLabel = MergEraUI.MakeText(card.transform, "BoosterPacksHeader", MergEraLocale.Get("gem_store.booster_packs"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, boosterSectionTop), TextAnchor.UpperCenter, 30, new Vector2(800, 38));
            sectionLabel.color = MergEraStyle.Accent;
            sectionLabel.fontStyle = FontStyle.Bold;

            const float boosterRowHeight = 130f;
            float boosterStart = boosterSectionTop - 50f;
            for (int i = 0; i < BoosterPacks.All.Length; i++)
            {
                var pack = BoosterPacks.All[i];
                float y = boosterStart - i * (boosterRowHeight + rowSpacing);
                BuildBoosterPackRow(card.transform, pack, y, boosterRowHeight);
            }
        }

        void BuildBoosterPackRow(Transform parent, BoosterPack pack, float topAnchoredY, float height)
        {
            var def = Boosters.Find(pack.boosterId);
            if (def == null) return;

            var row = new GameObject($"BoosterPack_{pack.boosterId}");
            row.transform.SetParent(parent, false);
            var rt = row.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0, topAnchoredY);
            rt.sizeDelta = new Vector2(900, height);

            var bg = MergEraStyle.SetRoundedBg(row, MergEraStyle.CornerPill,
                pack.featured ? def.iconColor.With(0.85f) : MergEraStyle.BgElevated.With(0.95f));
            bg.raycastTarget = false;
            MergEraStyle.AddShadow(bg, 0.12f, -3f);

            // Coloured booster icon on the left.
            var icon = new GameObject("Icon");
            icon.transform.SetParent(row.transform, false);
            var iconRt = icon.AddComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.anchoredPosition = new Vector2(58, 0);
            iconRt.sizeDelta = new Vector2(60, 60);
            var iconImg = icon.AddComponent<Image>();
            var iconSprite = Boosters.IconFor(def.id);
            iconImg.sprite = iconSprite != null ? iconSprite : MergeSprites.Circle;
            iconImg.color = iconSprite != null ? Color.white : def.iconColor;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            MergEraUI.MakeText(row.transform, "Charges", MergEraLocale.Format("gem_store.charges_format", pack.charges),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(110, 0), TextAnchor.MiddleLeft, 38, new Vector2(120, 80))
                .color = pack.featured ? Color.white : MergEraStyle.TextPrimary;

            MergEraUI.MakeText(row.transform, "Name", pack.displayName,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(20, 0), TextAnchor.MiddleCenter, 28, new Vector2(400, 80))
                .color = pack.featured ? Color.white : MergEraStyle.TextSecondary;

            if (pack.featured)
            {
                MergEraUI.MakeText(row.transform, "Tag", MergEraLocale.Get("gem_store.best_deal"),
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(20, -10), TextAnchor.UpperCenter, 22, new Vector2(300, 30))
                    .color = MergEraStyle.Gold;
            }

            MergEraUI.MakeButton(row.transform, "BuyBtn", MergEraLocale.Format("gem_store.buy_gems_format", pack.gemCost),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-30, 0), new Vector2(200, 90), 28,
                MergEraStyle.Success, () => OnBuyBoosterPack(pack));
        }

        void OnBuyBoosterPack(BoosterPack pack)
        {
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            if (profile == null) profile = PlayerProfile.Instance;
            if (profile == null) return;

            if (profile.data.gems < pack.gemCost)
            {
                if (feedbackText != null)
                {
                    feedbackText.text = MergEraLocale.Get("gem_store.not_enough_gems");
                    feedbackText.color = MergEraStyle.Danger;
                }
                return;
            }

            if (!profile.SpendGems(pack.gemCost)) return;
            profile.AddBoosters(pack.boosterId, pack.charges);

            if (feedbackText != null)
            {
                feedbackText.text = MergEraLocale.Format("gem_store.booster_added_format", pack.charges, pack.displayName);
                feedbackText.color = MergEraStyle.SuccessDark;
            }
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayCoin();
        }

        void BuildPackRow(Transform parent, GemPack pack, float topAnchoredY, float height)
        {
            var row = new GameObject($"Pack_{pack.displayName}");
            row.transform.SetParent(parent, false);
            var rt = row.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0, topAnchoredY);
            rt.sizeDelta = new Vector2(900, height);

            var bg = MergEraStyle.SetRoundedBg(row, MergEraStyle.CornerPill,
                pack.featured ? MergEraStyle.PrimaryDark.With(0.95f) : MergEraStyle.BgElevated.With(0.95f));
            bg.raycastTarget = false;
            MergEraStyle.AddShadow(bg, 0.12f, -3f);

            MergEraUI.MakeText(row.transform, "Gems", MergEraLocale.Format("gem_store.gems_format", pack.gems.ToString("N0")),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(40, 0), TextAnchor.MiddleLeft, 40, new Vector2(360, 100))
                .color = pack.featured ? Color.white : MergEraStyle.Gem;

            MergEraUI.MakeText(row.transform, "Name", pack.displayName,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-20, 0), TextAnchor.MiddleCenter, 36, new Vector2(320, 100))
                .color = pack.featured ? Color.white : MergEraStyle.TextPrimary;

            if (pack.featured)
            {
                MergEraUI.MakeText(row.transform, "Tag", MergEraLocale.Get("gem_store.best_value"),
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(-20, -16), TextAnchor.UpperCenter, 26, new Vector2(320, 36))
                    .color = new Color(0.95f, 0.85f, 0.40f);
            }

            MergEraUI.MakeButton(row.transform, "BuyBtn", pack.priceLabel,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-30, 0), new Vector2(220, 110), 38,
                MergEraStyle.Success, () => OnBuy(pack));
        }
    }
}
