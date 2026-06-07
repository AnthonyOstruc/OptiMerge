using UnityEngine;
using UnityEngine.UI;

namespace MergEra
{
    /// Modal shown when the pile overflows. Shows the session recap and offers
    /// Play Again or Continue (the latter will be ad-gated in Phase 5).
    public class GameOverPanel : ModalPanel
    {
        public MergeGameManager game;
        public PlayerProfile profile;
        public IAdProvider adProvider;

        Text scoreText;
        Text bestText;
        Text coinsText;
        Text eraText;

        Button continueButton;
        bool continueUsedThisSession;

        void Start()
        {
            if (game == null) game = FindAnyObjectByType<MergeGameManager>();
            if (profile == null) profile = PlayerProfile.Instance != null ? PlayerProfile.Instance : FindAnyObjectByType<PlayerProfile>();

            InitializeModal("GameOverPanelCanvas", 1200); // above HUD (1000) and HousePanel (1100)

            if (game != null)
            {
                game.OnGameOver += Show;
                game.OnRestart += HandleRestart;
            }
        }

        void OnDestroy()
        {
            if (game != null)
            {
                game.OnGameOver -= Show;
                game.OnRestart -= HandleRestart;
            }
        }

        protected override void OnShow() => Refresh();

        void HandleRestart()
        {
            // Reset the per-session continue flag. The panel is hidden by the caller
            // (OnPlayAgain / OnContinue) so timescale is already restored when this fires.
            continueUsedThisSession = false;
        }

        void Refresh()
        {
            int score = game != null ? game.score : 0;
            int best = profile != null ? profile.data.bestSessionScore : 0;
            int coins = game != null ? game.CoinsEarnedThisSession : 0;
            Era era = game != null ? game.highestEra : Era.Prehistory;

            if (scoreText != null) scoreText.text = $"{MergEraLocale.Get("game_over.score")}  {score:N0}";
            if (bestText != null) bestText.text = $"{MergEraLocale.Get("game_over.best")}   {best:N0}";
            if (coinsText != null) coinsText.text = $"{MergEraLocale.Get("game_over.coins_earned")}  {coins:N0}";
            if (eraText != null) eraText.text = $"{MergEraLocale.Get("game_over.reached")}  {FormatEra(era)}";

            if (continueButton != null) continueButton.interactable = !continueUsedThisSession;
        }

        void OnPlayAgain()
        {
            Debug.Log("MergEra: GameOverPanel.OnPlayAgain clicked.");
            // Restore timescale FIRST so spawner physics / Update tick normally when the
            // new piece spawns inside RestartGame().
            Hide();
            if (game != null) game.RestartGame();
        }

        void OnContinue()
        {
            Debug.Log("MergEra: GameOverPanel.OnContinue clicked.");
            if (continueUsedThisSession) return;
            if (adProvider == null) adProvider = MockAdProvider.Get();
            if (continueButton != null) continueButton.interactable = false;
            adProvider.ShowRewarded(rewarded =>
            {
                if (!rewarded)
                {
                    if (continueButton != null) continueButton.interactable = true;
                    Debug.Log("MergEra: ad not completed, Continue cancelled.");
                    return;
                }
                continueUsedThisSession = true;
                Hide();
                if (game != null) game.Continue();
            });
        }

        protected override void BuildLayout()
        {
            // Dim backdrop (NOT tap-to-dismiss — player must choose Play Again or Continue).
            MergEraUI.BuildBackdrop(root.transform, new Color(0.30f, 0.16f, 0.08f, 0.58f));

            // Card.
            var card = new GameObject("Card");
            card.transform.SetParent(root.transform, false);
            var cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(900, 1200);
            cardRt.anchoredPosition = Vector2.zero;
            var cardBg = card.AddComponent<Image>();
            cardBg.sprite = MergEraUIArt.DragonCardTall != null ? MergEraUIArt.DragonCardTall : MergeSprites.RoundedRect(MergEraStyle.CornerCard);
            cardBg.color = MergEraUIArt.DragonCardTall != null ? Color.white : MergEraStyle.BgSurface;
            cardBg.preserveAspect = false;
            if (MergEraUIArt.DragonCardTall == null)
                cardBg.type = Image.Type.Sliced;
            MergEraStyle.AddShadow(cardBg, 0.25f, -8f);
            card.AddComponent<UIPopIn>();

            // All text rows shifted down 70px from the legacy layout so the title clears
            // the decorative horizontal stroke baked into the DragonCardTall sprite.
            var title = MergEraUI.MakeText(card.transform, "Title", MergEraLocale.Get("game_over.title").ToUpperInvariant(),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -150), TextAnchor.UpperCenter, 90, new Vector2(800, 110));
            title.color = MergEraStyle.Danger;
            MergEraStyle.AddShadow(title);

            scoreText = MergEraUI.MakeText(card.transform, "Score", "Score  0",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -310), TextAnchor.UpperCenter, 56, new Vector2(800, 80));
            scoreText.color = MergEraStyle.TextPrimary;

            bestText = MergEraUI.MakeText(card.transform, "Best", "Best   0",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -400), TextAnchor.UpperCenter, 40, new Vector2(800, 60));
            bestText.color = MergEraStyle.TextSecondary;

            eraText = MergEraUI.MakeText(card.transform, "Era", "Reached  Dragon Hatchery",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -490), TextAnchor.UpperCenter, 36, new Vector2(800, 60));
            eraText.color = MergEraStyle.TextSecondary;

            coinsText = MergEraUI.MakeText(card.transform, "Coins", "Coins earned  0",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -580), TextAnchor.UpperCenter, 36, new Vector2(800, 60));
            coinsText.color = MergEraStyle.Gold;

            continueButton = MergEraUI.MakeButton(card.transform, "ContinueBtn", MergEraLocale.Get("game_over.continue_ad"),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 260), new Vector2(740, 140), 44,
                MergEraStyle.Warning, OnContinue);

            MergEraUI.MakeButton(card.transform, "PlayAgainBtn", MergEraLocale.Get("game_over.play_again"),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 100), new Vector2(740, 140), 50,
                MergEraStyle.Success, OnPlayAgain);
        }

        static string FormatEra(Era e) => MergEraLocale.Get($"era.{(int)e}_name");
    }
}
