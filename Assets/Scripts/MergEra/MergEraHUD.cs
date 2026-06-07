using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MergEra
{
    /// Programmatically built HUD.
    /// Top band: Era / Score / Next-piece preview.
    /// Bottom band: Level / XP progress bar / Coins.
    /// Floating: combo and level-up flashes.
    public class MergEraHUD : MonoBehaviour
    {
        // Top band laid out as three stacked zones:
        //   utility row (currencies + pause + map)
        //   hero row    (big score, era underneath, next-tile on the right)
        //   goal strip  (level + goal progress + moves) — kept tall enough to stay legible on
        //               6"+ phones; goal progress is the densest line in the HUD, so it gets
        //               the most vertical room and the largest secondary font.
        const float HeaderSafeDrop = 32f;     // device top inset (notch / status bar room)
        const float UtilityRowHeight = 72f;
        // Hero row used to host the giant SCORE + era text. Simplified to just the NEXT
        // tile preview, so its height only needs to cover the tile + small breathing room.
        const float HeroRowHeight = 116f;
        const float GoalRowHeight = 72f;
        const float HeaderHeight = HeaderSafeDrop + UtilityRowHeight + HeroRowHeight + GoalRowHeight;

        // Footer band: house button (128px) + level badge + XP bar. Height needs to fit the
        // 128 + ~50 padding house tile and leave room for the XP bar value text above the bar.
        const float FooterHeight = 200f;

        public MergeGameManager game;
        public MergeSpawner spawner;
        public PlayerProfile profile;
        public HousePanel housePanel;
        public SettingsPanel settingsPanel;
        public GemStorePanel gemStorePanel;
        public LevelMapPanel levelMapPanel;
        public DailyQuestPanel dailyQuestPanel;

        Text scoreText;
        Text eraText;
        Text challengeText;
        Text movesText;
        Text goalText;
        Text nextLabelText;
        Text nextText;
        Image nextFrame;
        Image nextDot;
        Image nextIcon;

        Text gemsText;
        Text livesText;
        Text livesTimerText;
        Image livesIcon;
        float livesTimerCooldown;

        Text levelText;
        Text coinsText;
        Image xpBarFill;
        RectTransform xpBarTrackRect;
        RectTransform xpBarFillRect;
        float xpBarTrackWidth;
        Text xpBarText;

        Image magicMergeIcon;
        Text magicMergeCount;
        Button magicMergeButton;

        Image timeSlowBg;
        Text timeSlowCount;
        Button timeSlowButton;

        Image hammerBg;
        Text hammerCount;
        Button hammerButton;
        Text hammerArmedHint;

        Image houseButtonRoof;
        Image houseButtonBody;
        Image houseButtonDoor;
        Text houseButtonLabel;

        Text comboText;
        Text levelUpText;

        Canvas canvas;
        RectTransform hudRoot; // safe-area container; all HUD children parent to this
        Font font;

        GameObject pauseBadge;

        Coroutine comboFade;
        Coroutine levelUpFade;
        Coroutine goalPulseRoutine;
        Coroutine movesPulseRoutine;
        int lastSeenMovesRemaining = int.MaxValue;

        // Snapshot of the last-rendered goal progress. When any tracker advances we play a
        // green pulse on the goal text so the player gets a discrete "I'm getting closer"
        // signal on every meaningful tick — the same micro-reward Candy Crush leans on.
        int lastSeenTileProgress;
        int lastSeenMerges;
        int lastSeenBestCombo;
        int lastSeenScore;
        int lastSeenBlockers;
        bool almostDoneFired;

        void Start()
        {
            if (game == null) game = FindAnyObjectByType<MergeGameManager>();
            if (spawner == null) spawner = FindAnyObjectByType<MergeSpawner>();
            if (profile == null) profile = PlayerProfile.Instance != null ? PlayerProfile.Instance : FindAnyObjectByType<PlayerProfile>();

            BuildCanvas();
            BuildLabels();

            if (game != null)
            {
                game.OnScoreChanged += SetScore;
                game.OnEraReached += SetEra;
                game.OnMerged += HandleMerged;
                game.OnChallengeProgressChanged += RefreshChallengeUI;
                game.OnRestart += HandleRestart;
                game.OnTimeSlowActiveChanged += HandleTimeSlowActive;
                game.OnHammerArmedChanged += HandleHammerArmedChanged;
                SetScore(game.score);
                SetEra(game.highestEra);
                RefreshChallengeUI();
            }
            if (spawner != null)
            {
                spawner.OnNextChanged += SetNext;
                SetNext(spawner.NextData);
            }
            if (profile != null)
            {
                profile.OnXpChanged += HandleXpChanged;
                profile.OnLevelUp += HandleLevelUp;
                profile.OnBoosterGifted += HandleBoosterGifted;
                profile.OnBoosterInventoryChanged += RefreshMagicMergeButton;
                profile.OnCoinsChanged += SetCoins;
                profile.OnGemsChanged += SetGems;
                profile.OnLivesChanged += SetLives;
                profile.OnHouseStageChanged += HandleHouseStageChanged;
                profile.OnAchievementClaimed += RefreshPauseBadge;
                profile.OnLifetimeStatsChanged += RefreshPauseBadge;
                RefreshProfileUI();
                RefreshHouseButton();
                SetLives(profile.data.lives);
                RefreshPauseBadge();
            }
        }

        void Update()
        {
            // Tick the lives countdown roughly once per second so the modal-free HUD also
            // shows the regen timer accurately. Uses unscaled time so paused gameplay
            // doesn't freeze the heartbeat.
            if (profile == null || livesTimerText == null) return;
            livesTimerCooldown -= Time.unscaledDeltaTime;
            if (livesTimerCooldown > 0f) return;
            livesTimerCooldown = 1f;
            profile.RefreshLives();
            UpdateLivesTimerLabel();
        }

        void OnDestroy()
        {
            if (game != null)
            {
                game.OnScoreChanged -= SetScore;
                game.OnEraReached -= SetEra;
                game.OnMerged -= HandleMerged;
                game.OnChallengeProgressChanged -= RefreshChallengeUI;
                game.OnRestart -= HandleRestart;
                game.OnTimeSlowActiveChanged -= HandleTimeSlowActive;
                game.OnHammerArmedChanged -= HandleHammerArmedChanged;
            }
            if (spawner != null) spawner.OnNextChanged -= SetNext;
            if (profile != null)
            {
                profile.OnXpChanged -= HandleXpChanged;
                profile.OnLevelUp -= HandleLevelUp;
                profile.OnBoosterGifted -= HandleBoosterGifted;
                profile.OnBoosterInventoryChanged -= RefreshMagicMergeButton;
                profile.OnCoinsChanged -= SetCoins;
                profile.OnGemsChanged -= SetGems;
                profile.OnLivesChanged -= SetLives;
                profile.OnHouseStageChanged -= HandleHouseStageChanged;
                profile.OnAchievementClaimed -= RefreshPauseBadge;
                profile.OnLifetimeStatsChanged -= RefreshPauseBadge;
            }
        }

        void BuildCanvas()
        {
            var canvasGO = new GameObject("MergEraHUDCanvas");
            canvasGO.transform.SetParent(transform, false);
            canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();

            // Safe-area container — fills the canvas on desktop / non-notched devices,
            // shrinks to Screen.safeArea on phones with notches / home indicators.
            var safeGo = new GameObject("SafeArea");
            safeGo.transform.SetParent(canvasGO.transform, false);
            hudRoot = safeGo.AddComponent<RectTransform>();
            hudRoot.anchorMin = Vector2.zero;
            hudRoot.anchorMax = Vector2.one;
            hudRoot.offsetMin = Vector2.zero;
            hudRoot.offsetMax = Vector2.zero;
            safeGo.AddComponent<MergEraSafeArea>();

            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        void BuildLabels()
        {
            // ===== Top band (utility / hero / goal) =====
            BuildBand("HeaderPanel", topAligned: true, height: HeaderHeight, alpha: 0.88f);
            BuildHudLine("HeaderDivider", topAligned: true, yOffset: -HeaderHeight, color: MergEraStyle.Divider.With(0.6f));

            // --- Utility row (small currencies + pause + map) ---
            float utilityY = -HeaderSafeDrop - UtilityRowHeight * 0.5f;

            var pauseGo = BuildCornerButton("PauseButton",
                new Vector2(0f, 1f), new Vector2(28, utilityY + 36f), "II",
                MergEraStyle.BgElevated.With(0.94f), OnPauseClicked);
            BuildPauseBadge(pauseGo);

            BuildCornerButton("MapButton",
                new Vector2(1f, 1f), new Vector2(-28, utilityY + 36f), "MAP",
                MergEraStyle.Warning, OnMapClicked);

            // Currency chips, sized to the value text. Tap the + or coins/gems text to open the store.
            BuildCurrencyChip(out coinsText, "Coins",
                new Vector2(0.5f, 1f), new Vector2(-12f, utilityY),
                MergEraStyle.Gold.With(0.18f), MergEraStyle.Gold, anchorRight: true);

            BuildCurrencyChip(out gemsText, "Gems",
                new Vector2(0.5f, 1f), new Vector2(12f, utilityY),
                MergEraStyle.Gem.With(0.20f), MergEraStyle.Gem, anchorRight: false);

            // Tap the Gems chip → opens the gem store. Wired via an invisible button covering it.
            BuildChipButton("GemShopHit",
                new Vector2(0.5f, 1f), new Vector2(12f, utilityY),
                new Vector2(180f, 60f), OnGemShopClicked);

            // Lives chip, between the pause button and the coin chip.
            BuildLivesChip(new Vector2(0f, 1f), new Vector2(120f, utilityY));

            // --- Hero row (NEXT piece preview only — score/era moved out for a cleaner HUD) ---
            float heroTop = -HeaderSafeDrop - UtilityRowHeight;
            float heroCenterY = heroTop - HeroRowHeight * 0.5f;

            // Next-piece tile centered in the row. Caption sits just above it.
            float tileSize = 96f;
            nextLabelText = MakeText("NextLabel", MergEraLocale.Get("hud.next").ToUpperInvariant(),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, heroCenterY + tileSize * 0.5f + 4f), TextAnchor.UpperCenter, 18);
            nextLabelText.rectTransform.sizeDelta = new Vector2(270f, 24f);
            nextLabelText.color = MergEraStyle.TextMuted;
            nextLabelText.fontStyle = FontStyle.Bold;
            MergEraStyle.FitText(nextLabelText, 12);

            BuildHudPill("NextFrame",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, heroCenterY), new Vector2(tileSize, tileSize),
                MergEraStyle.BgElevated.With(0.96f));

            nextFrame = MakeDot("NextTileFrame",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, heroCenterY), tileSize - 8f);

            nextDot = MakeDot("NextTileFace",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, heroCenterY), tileSize - 22f);

            var nextIconGo = new GameObject("NextSprite");
            nextIconGo.transform.SetParent(hudRoot, false);
            var nextIconRt = nextIconGo.AddComponent<RectTransform>();
            nextIconRt.anchorMin = new Vector2(0.5f, 1f);
            nextIconRt.anchorMax = new Vector2(0.5f, 1f);
            nextIconRt.pivot = new Vector2(0.5f, 0.5f);
            nextIconRt.anchoredPosition = new Vector2(0f, heroCenterY + 1f);
            nextIconRt.sizeDelta = new Vector2(tileSize - 24f, tileSize - 24f);
            nextIcon = nextIconGo.AddComponent<Image>();
            nextIcon.color = Color.white;
            nextIcon.preserveAspect = true;
            nextIcon.raycastTarget = false;

            nextText = MakeText("NextValue", "2",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(tileSize * 0.36f, heroCenterY - tileSize * 0.34f), TextAnchor.MiddleCenter, 22);
            nextText.rectTransform.sizeDelta = new Vector2(44f, 32f);
            nextText.fontStyle = FontStyle.Bold;
            nextText.resizeTextForBestFit = true;
            nextText.resizeTextMinSize = 14;
            nextText.resizeTextMaxSize = 22;
            MergEraStyle.AddShadow(nextText, 0.18f, -2f);

            // --- Goal strip (bottom of header band) ---
            // Two columns: goal progress (left) | Moves X (right). The LV X badge was removed
            // for clarity — the player already sees their level in the intro modal.
            float goalCenterY = -HeaderHeight + GoalRowHeight * 0.5f;
            BuildHudPill("GoalStrip",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, goalCenterY), new Vector2(1020f, GoalRowHeight - 10f),
                MergEraStyle.BgElevated.With(0.55f));

            movesText = MakeText("MovesText", MergEraLocale.Format("hud.moves_format", 0),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0.5f),
                new Vector2(-40f, goalCenterY), TextAnchor.MiddleRight, 30);
            movesText.rectTransform.sizeDelta = new Vector2(240f, GoalRowHeight - 16f);
            movesText.color = MergEraStyle.TextPrimary;
            movesText.fontStyle = FontStyle.Bold;

            // Goal text occupies the left & center of the strip; moves text owns the right.
            // Wider sizeDelta + left-align keeps long multi-segment goals readable.
            goalText = MakeText("GoalText", MergEraLocale.Get("hud.goal"),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(40f, goalCenterY), TextAnchor.MiddleLeft, 26);
            goalText.rectTransform.sizeDelta = new Vector2(720f, GoalRowHeight - 16f);
            goalText.color = MergEraStyle.TextSecondary;
            goalText.fontStyle = FontStyle.Bold;
            // Multi-goal levels show several segments separated by "·" — let the text shrink
            // before truncating so nothing gets cut on narrower phones.
            goalText.resizeTextForBestFit = true;
            goalText.resizeTextMinSize = 18;
            goalText.resizeTextMaxSize = 26;

            // ===== Bottom band =====
            BuildBand("FooterPanel", topAligned: false, height: FooterHeight, alpha: 0.88f);
            BuildHudLine("FooterDivider", topAligned: false, yOffset: FooterHeight, color: MergEraStyle.Divider.With(0.6f));

            // Mid-level booster buttons. Stacked column on the right side, just above the
            // footer band so they're reachable but stay out of the playfield drag area.
            BuildMagicMergeButton();
            BuildTimeSlowButton();
            BuildHammerButton();

            // House button on the far left.
            BuildHouseButton();

            // Level badge to the right of the house button.
            levelText = MakeText("LevelText", MergEraLocale.Format("flash.lv_format", 1),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0.5f),
                new Vector2(186f, FooterHeight * 0.5f), TextAnchor.MiddleLeft, 32);
            levelText.rectTransform.sizeDelta = new Vector2(150f, 50f);
            levelText.color = MergEraStyle.TextPrimary;
            levelText.fontStyle = FontStyle.Bold;

            BuildXpBar();

            // ===== Floating labels =====
            comboText = MakeText("ComboText", "",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, 200), TextAnchor.MiddleCenter, 80);
            comboText.color = new Color(1f, 0.85f, 0.3f);
            SetAlpha(comboText, 0f);

            levelUpText = MakeText("LevelUpText", "",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, -200), TextAnchor.MiddleCenter, 100);
            levelUpText.color = new Color(0.4f, 1f, 0.6f);
            SetAlpha(levelUpText, 0f);
        }

        void BuildBand(string name, bool topAligned, float height, float alpha)
        {
            var go = new GameObject(name);
            go.transform.SetParent(hudRoot, false);
            var rt = go.AddComponent<RectTransform>();
            float y = topAligned ? 1f : 0f;
            rt.anchorMin = new Vector2(0f, y);
            rt.anchorMax = new Vector2(1f, y);
            rt.pivot = new Vector2(0.5f, y);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, height);

            var img = go.AddComponent<Image>();
            var art = topAligned ? MergEraUIArt.HudHeader : MergEraUIArt.HudFooter;
            if (art != null)
            {
                img.sprite = art;
                img.color = Color.white.With(alpha);
                img.preserveAspect = false;
            }
            else
            {
                img.sprite = MergeSprites.Square;
                img.color = MergEraStyle.BgSurface.With(alpha);
            }
            img.raycastTarget = false;
        }

        void BuildHudLine(string name, bool topAligned, float yOffset, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(hudRoot, false);
            var rt = go.AddComponent<RectTransform>();
            float y = topAligned ? 1f : 0f;
            rt.anchorMin = new Vector2(0f, y);
            rt.anchorMax = new Vector2(1f, y);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, yOffset);
            rt.sizeDelta = new Vector2(0f, 5f);

            var img = go.AddComponent<Image>();
            var divider = MergEraUIArt.HudDivider;
            img.sprite = divider != null ? divider : MergeSprites.Square;
            img.color = divider != null ? Color.white.With(color.a) : color;
            img.preserveAspect = false;
            img.raycastTarget = false;
        }

        void BuildHudPill(string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(hudRoot, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = MergEraStyle.SetRoundedBg(go, MergEraStyle.CornerPill, color);
            img.raycastTarget = false;
            MergEraStyle.AddShadow(img, 0.18f, -4f);
        }

        /// Small pill displaying a currency (coins / gems). The numeric text is returned via
        /// `valueText` so the caller can update it without having to track the chip itself.
        void BuildCurrencyChip(out Text valueText, string label, Vector2 anchor, Vector2 pos,
            Color bgColor, Color textColor, bool anchorRight)
        {
            Vector2 chipSize = new Vector2(170f, 54f);
            Vector2 pivot = anchorRight ? new Vector2(1f, 0.5f) : new Vector2(0f, 0.5f);

            // Background pill.
            var pill = new GameObject(label + "Chip");
            pill.transform.SetParent(hudRoot, false);
            var pillRt = pill.AddComponent<RectTransform>();
            pillRt.anchorMin = anchor;
            pillRt.anchorMax = anchor;
            pillRt.pivot = pivot;
            pillRt.anchoredPosition = pos;
            pillRt.sizeDelta = chipSize;
            var pillImg = MergEraStyle.SetRoundedBg(pill, MergEraStyle.CornerPill, bgColor);
            pillImg.raycastTarget = false;
            MergEraStyle.AddShadow(pillImg, 0.18f, -3f);

            // Coloured circular icon at one edge of the chip.
            float iconSize = chipSize.y - 16f;
            float iconX = anchorRight ? -8f - iconSize * 0.5f : 8f + iconSize * 0.5f;
            var icon = new GameObject(label + "Icon");
            icon.transform.SetParent(pill.transform, false);
            var iconRt = icon.AddComponent<RectTransform>();
            iconRt.anchorMin = anchorRight ? new Vector2(1f, 0.5f) : new Vector2(0f, 0.5f);
            iconRt.anchorMax = iconRt.anchorMin;
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.anchoredPosition = new Vector2(iconX, 0f);
            iconRt.sizeDelta = new Vector2(iconSize, iconSize);
            var iconImg = icon.AddComponent<Image>();
            var currencyIcon = MergEraUIArt.CurrencyIcon(label);
            iconImg.sprite = currencyIcon != null ? currencyIcon : MergeSprites.Circle;
            iconImg.color = currencyIcon != null ? Color.white : textColor;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            // Value label aligned away from the icon.
            float textInset = 16f + iconSize + 4f;
            var textGo = new GameObject(label + "Value");
            textGo.transform.SetParent(pill.transform, false);
            var textRt = textGo.AddComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.pivot = new Vector2(0.5f, 0.5f);
            textRt.offsetMin = anchorRight ? new Vector2(12f, 0f) : new Vector2(textInset, 0f);
            textRt.offsetMax = anchorRight ? new Vector2(-textInset, 0f) : new Vector2(-12f, 0f);
            valueText = textGo.AddComponent<Text>();
            valueText.text = "0";
            valueText.font = font;
            valueText.fontSize = 26;
            valueText.color = MergEraStyle.TextPrimary;
            valueText.alignment = anchorRight ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            valueText.fontStyle = FontStyle.Bold;
            MergEraStyle.FitText(valueText, 18);
            valueText.raycastTarget = false;
        }

        /// Lives chip: red heart icon, "n/5" text, optional countdown timer when not full.
        /// Tapping the chip opens the OutOfLives modal so the player can refill.
        void BuildLivesChip(Vector2 anchor, Vector2 pos)
        {
            Vector2 chipSize = new Vector2(170f, 54f);
            Vector2 pivot = new Vector2(0f, 0.5f);

            var pill = new GameObject("LivesChip");
            pill.transform.SetParent(hudRoot, false);
            var pillRt = pill.AddComponent<RectTransform>();
            pillRt.anchorMin = anchor;
            pillRt.anchorMax = anchor;
            pillRt.pivot = pivot;
            pillRt.anchoredPosition = pos;
            pillRt.sizeDelta = chipSize;
            var pillImg = MergEraStyle.SetRoundedBg(pill, MergEraStyle.CornerPill, MergEraStyle.Danger.With(0.18f));
            pillImg.raycastTarget = true;
            MergEraStyle.AddShadow(pillImg, 0.18f, -3f);

            var btn = pill.AddComponent<Button>();
            btn.targetGraphic = pillImg;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(OnLivesClicked);

            float iconSize = chipSize.y - 16f;
            var icon = new GameObject("LivesIcon");
            icon.transform.SetParent(pill.transform, false);
            var iconRt = icon.AddComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.anchoredPosition = new Vector2(8f + iconSize * 0.5f, 0f);
            iconRt.sizeDelta = new Vector2(iconSize, iconSize);
            livesIcon = icon.AddComponent<Image>();
            livesIcon.sprite = MergEraUIArt.Heart != null ? MergEraUIArt.Heart : MergeSprites.Circle;
            livesIcon.color = MergEraUIArt.Heart != null ? Color.white : MergEraStyle.Danger;
            livesIcon.preserveAspect = true;
            livesIcon.raycastTarget = false;

            float textInset = 16f + iconSize + 4f;
            var textGo = new GameObject("LivesText");
            textGo.transform.SetParent(pill.transform, false);
            var textRt = textGo.AddComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.pivot = new Vector2(0.5f, 0.5f);
            textRt.offsetMin = new Vector2(textInset, 0f);
            textRt.offsetMax = new Vector2(-12f, 0f);
            livesText = textGo.AddComponent<Text>();
            livesText.text = "5";
            livesText.font = font;
            livesText.fontSize = 26;
            livesText.color = MergEraStyle.TextPrimary;
            livesText.alignment = TextAnchor.MiddleLeft;
            livesText.fontStyle = FontStyle.Bold;
            MergEraStyle.FitText(livesText, 18);
            livesText.raycastTarget = false;

            // Small countdown timer text sitting just below the chip when lives aren't full.
            var timerGo = new GameObject("LivesTimer");
            timerGo.transform.SetParent(pill.transform, false);
            var timerRt = timerGo.AddComponent<RectTransform>();
            timerRt.anchorMin = new Vector2(0f, 0f);
            timerRt.anchorMax = new Vector2(1f, 0f);
            timerRt.pivot = new Vector2(0.5f, 1f);
            timerRt.anchoredPosition = new Vector2(0f, -6f);
            timerRt.sizeDelta = new Vector2(0f, 22f);
            livesTimerText = timerGo.AddComponent<Text>();
            livesTimerText.text = "";
            livesTimerText.font = font;
            livesTimerText.fontSize = 18;
            livesTimerText.color = MergEraStyle.TextMuted;
            livesTimerText.alignment = TextAnchor.UpperCenter;
            livesTimerText.fontStyle = FontStyle.Bold;
            MergEraStyle.FitText(livesTimerText, 12);
            livesTimerText.raycastTarget = false;
        }

        void OnLivesClicked()
        {
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            if (game != null && game.outOfLivesPanel != null) game.outOfLivesPanel.Show();
            else
            {
                var panel = FindAnyObjectByType<OutOfLivesPanel>();
                if (panel != null) panel.Show();
            }
        }

        public void SetLives(int lives)
        {
            if (livesText != null && profile != null) livesText.text = $"{lives}/{profile.data.maxLives}";
            UpdateLivesTimerLabel();
        }

        void UpdateLivesTimerLabel()
        {
            if (profile == null || livesTimerText == null) return;
            int max = profile.data.maxLives;
            if (profile.data.lives >= max)
            {
                livesTimerText.text = "";
                return;
            }
            var remaining = profile.TimeUntilNextLife();
            livesTimerText.text = remaining.TotalHours >= 1
                ? $"+1 in {(int)remaining.TotalHours}h {remaining.Minutes:00}m"
                : $"+1 in {remaining.Minutes:00}:{remaining.Seconds:00}";
        }

        /// Transparent click-catcher sized to overlap a chip — used to make currency chips
        /// tappable without messing up their visual hierarchy.
        void BuildChipButton(string name, Vector2 anchor, Vector2 pos, Vector2 size,
            UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(hudRoot, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = MergeSprites.Square;
            img.color = new Color(0f, 0f, 0f, 0f);
            img.raycastTarget = true;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(onClick);
        }

        void BuildXpBar()
        {
            // Stretched horizontally between the level badge area and the right edge of the
            // footer band. Two stacked elements: the value text on top, the rounded bar below.
            float trackHeight = 24f;
            float barLeftInset = 350f;
            float barRightInset = 40f;
            float barCenterY = FooterHeight * 0.5f - 8f;

            // Approximate width at 1080-wide reference so the SetXpProgress math still works.
            xpBarTrackWidth = 1080f - barLeftInset - barRightInset;

            // Track (rounded background).
            var track = new GameObject("XpBarTrack");
            track.transform.SetParent(hudRoot, false);
            xpBarTrackRect = track.AddComponent<RectTransform>();
            xpBarTrackRect.anchorMin = new Vector2(0f, 0f);
            xpBarTrackRect.anchorMax = new Vector2(1f, 0f);
            xpBarTrackRect.pivot = new Vector2(0.5f, 0.5f);
            xpBarTrackRect.anchoredPosition = new Vector2((barLeftInset - barRightInset) * 0.5f, barCenterY);
            xpBarTrackRect.offsetMin = new Vector2(barLeftInset, xpBarTrackRect.offsetMin.y);
            xpBarTrackRect.offsetMax = new Vector2(-barRightInset, xpBarTrackRect.offsetMax.y);
            xpBarTrackRect.sizeDelta = new Vector2(xpBarTrackRect.sizeDelta.x, trackHeight);
            var trackImg = MergEraStyle.SetRoundedBg(track, MergEraStyle.CornerPill, MergEraStyle.BgElevated.With(0.85f));
            trackImg.raycastTarget = false;

            // Fill anchored to the left side of the track, width updated via SetXpProgress.
            var fillGo = new GameObject("XpBarFill");
            fillGo.transform.SetParent(track.transform, false);
            xpBarFillRect = fillGo.AddComponent<RectTransform>();
            xpBarFillRect.anchorMin = new Vector2(0f, 0.5f);
            xpBarFillRect.anchorMax = new Vector2(0f, 0.5f);
            xpBarFillRect.pivot = new Vector2(0f, 0.5f);
            xpBarFillRect.anchoredPosition = Vector2.zero;
            xpBarFillRect.sizeDelta = new Vector2(0f, trackHeight);
            xpBarFill = MergEraStyle.SetRoundedBg(fillGo, MergEraStyle.CornerPill, MergEraStyle.XpFill);
            xpBarFill.type = Image.Type.Sliced;
            xpBarFill.raycastTarget = false;

            // Value text, just above the bar.
            xpBarText = MakeText("XpBarText", "0 / 100",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                Vector2.zero, TextAnchor.LowerCenter, 24);
            var xtRt = xpBarText.rectTransform;
            xtRt.offsetMin = new Vector2(barLeftInset, barCenterY + trackHeight * 0.5f + 6f);
            xtRt.offsetMax = new Vector2(-barRightInset, barCenterY + trackHeight * 0.5f + 40f);
            xpBarText.color = MergEraStyle.TextMuted;
            xpBarText.fontStyle = FontStyle.Bold;
            MergEraStyle.FitText(xpBarText, 16);
        }

        void BuildMagicMergeButton()
        {
            var def = Boosters.Find(Boosters.MagicMerge);
            Color tint = def != null ? def.iconColor : MergEraStyle.Success;

            var go = new GameObject("MagicMergeButton");
            go.transform.SetParent(hudRoot, false);
            var rt = go.AddComponent<RectTransform>();
            // Right-side anchored, vertically positioned just above the footer band so it's
            // out of the falling-piece interaction zone.
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-30f, FooterHeight + 36f);
            rt.sizeDelta = new Vector2(110f, 110f);

            var bg = MergEraStyle.SetRoundedBg(go, MergEraStyle.CornerButton, tint);
            MergEraStyle.AddShadow(bg, 0.22f, -4f);

            magicMergeButton = go.AddComponent<Button>();
            magicMergeButton.targetGraphic = bg;
            magicMergeButton.onClick.AddListener(OnMagicMergeClicked);
            MergEraStyle.StyleButton(magicMergeButton, tint);
            go.AddComponent<UIButtonPress>();

            // Big "M" glyph as the icon (TextMeshPro upgrade will replace this with a sprite later).
            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(go.transform, false);
            var iconRt = iconGo.AddComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = new Vector2(0, 18);
            iconRt.offsetMax = new Vector2(0, 0);
            var iconTxt = iconGo.AddComponent<Text>();
            iconTxt.text = "M";
            iconTxt.font = font;
            iconTxt.fontSize = 64;
            iconTxt.fontStyle = FontStyle.Bold;
            iconTxt.alignment = TextAnchor.MiddleCenter;
            iconTxt.color = MergEraStyle.ButtonText(tint);
            iconTxt.raycastTarget = false;

            // Placeholder Image on a separate child GameObject — Text and Image can't share
            // a CanvasRenderer, so adding Image to iconGo (which already has Text) returns null.
            var iconImgGo = new GameObject("IconImage");
            iconImgGo.transform.SetParent(go.transform, false);
            var iconImgRt = iconImgGo.AddComponent<RectTransform>();
            iconImgRt.anchorMin = Vector2.zero;
            iconImgRt.anchorMax = Vector2.one;
            iconImgRt.offsetMin = new Vector2(0, 18);
            iconImgRt.offsetMax = new Vector2(0, 0);
            magicMergeIcon = iconImgGo.AddComponent<Image>();
            magicMergeIcon.raycastTarget = false;
            magicMergeIcon.enabled = false;
            var magicSprite = Boosters.IconFor(Boosters.MagicMerge);
            if (magicSprite != null)
            {
                magicMergeIcon.sprite = magicSprite;
                magicMergeIcon.color = Color.white;
                magicMergeIcon.preserveAspect = true;
                magicMergeIcon.enabled = true;
                iconTxt.enabled = false;
            }

            // Charge count badge across the bottom edge of the button.
            var countGo = new GameObject("Count");
            countGo.transform.SetParent(go.transform, false);
            var countRt = countGo.AddComponent<RectTransform>();
            countRt.anchorMin = new Vector2(0f, 0f);
            countRt.anchorMax = new Vector2(1f, 0f);
            countRt.pivot = new Vector2(0.5f, 0f);
            countRt.anchoredPosition = new Vector2(0, 6);
            countRt.sizeDelta = new Vector2(0, 24);
            magicMergeCount = countGo.AddComponent<Text>();
            magicMergeCount.text = "x0";
            magicMergeCount.font = font;
            magicMergeCount.fontSize = 20;
            magicMergeCount.fontStyle = FontStyle.Bold;
            magicMergeCount.alignment = TextAnchor.LowerCenter;
            magicMergeCount.color = Color.white;
            magicMergeCount.raycastTarget = false;

            RefreshMagicMergeButton();
        }

        Image BuildButtonIconImage(Transform parent, Sprite sprite)
        {
            var iconImgGo = new GameObject("IconImage");
            iconImgGo.transform.SetParent(parent, false);
            var iconImgRt = iconImgGo.AddComponent<RectTransform>();
            iconImgRt.anchorMin = Vector2.zero;
            iconImgRt.anchorMax = Vector2.one;
            iconImgRt.offsetMin = new Vector2(10f, 18f);
            iconImgRt.offsetMax = new Vector2(-10f, -2f);

            var icon = iconImgGo.AddComponent<Image>();
            icon.sprite = sprite;
            icon.color = Color.white;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            return icon;
        }

        void RefreshMagicMergeButton()
        {
            if (magicMergeCount != null && magicMergeButton != null)
            {
                int count = profile != null ? profile.GetBoosterCount(Boosters.MagicMerge) : 0;
                magicMergeCount.text = $"x{count}";
                magicMergeButton.interactable = count > 0;
            }
            // OnBoosterInventoryChanged fires once for any booster, so we refresh all
            // in-game booster buttons from the same hook.
            RefreshTimeSlowButton();
            RefreshHammerButton();
        }

        void OnMagicMergeClicked()
        {
            if (game == null) return;
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            bool used = game.TryUseMagicMerge();
            if (!used) FlashCombo(MergEraLocale.Get("flash.no_pair"));
        }

        void BuildTimeSlowButton()
        {
            var def = Boosters.Find(Boosters.TimeSlow);
            Color tint = def != null ? def.iconColor : MergEraStyle.Primary;

            var go = new GameObject("TimeSlowButton");
            go.transform.SetParent(hudRoot, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            // Sits directly above the Magic Merge button (110 height + 24 gap above it).
            rt.anchoredPosition = new Vector2(-30f, FooterHeight + 36f + 110f + 24f);
            rt.sizeDelta = new Vector2(110f, 110f);

            timeSlowBg = MergEraStyle.SetRoundedBg(go, MergEraStyle.CornerButton, tint);
            MergEraStyle.AddShadow(timeSlowBg, 0.22f, -4f);

            timeSlowButton = go.AddComponent<Button>();
            timeSlowButton.targetGraphic = timeSlowBg;
            timeSlowButton.onClick.AddListener(OnTimeSlowClicked);
            MergEraStyle.StyleButton(timeSlowButton, tint);
            go.AddComponent<UIButtonPress>();

            // "T" glyph as the icon.
            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(go.transform, false);
            var iconRt = iconGo.AddComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = new Vector2(0, 18);
            iconRt.offsetMax = new Vector2(0, 0);
            var iconTxt = iconGo.AddComponent<Text>();
            iconTxt.text = "T";
            iconTxt.font = font;
            iconTxt.fontSize = 64;
            iconTxt.fontStyle = FontStyle.Bold;
            iconTxt.alignment = TextAnchor.MiddleCenter;
            iconTxt.color = MergEraStyle.ButtonText(tint);
            iconTxt.raycastTarget = false;
            var timeSlowSprite = Boosters.IconFor(Boosters.TimeSlow);
            if (timeSlowSprite != null)
            {
                iconTxt.enabled = false;
                BuildButtonIconImage(go.transform, timeSlowSprite);
            }

            // Charge count badge across the bottom edge.
            var countGo = new GameObject("Count");
            countGo.transform.SetParent(go.transform, false);
            var countRt = countGo.AddComponent<RectTransform>();
            countRt.anchorMin = new Vector2(0f, 0f);
            countRt.anchorMax = new Vector2(1f, 0f);
            countRt.pivot = new Vector2(0.5f, 0f);
            countRt.anchoredPosition = new Vector2(0, 6);
            countRt.sizeDelta = new Vector2(0, 24);
            timeSlowCount = countGo.AddComponent<Text>();
            timeSlowCount.text = "x0";
            timeSlowCount.font = font;
            timeSlowCount.fontSize = 20;
            timeSlowCount.fontStyle = FontStyle.Bold;
            timeSlowCount.alignment = TextAnchor.LowerCenter;
            timeSlowCount.color = Color.white;
            timeSlowCount.raycastTarget = false;

            RefreshTimeSlowButton();
        }

        void RefreshTimeSlowButton()
        {
            if (timeSlowCount == null || timeSlowButton == null) return;
            int count = profile != null ? profile.GetBoosterCount(Boosters.TimeSlow) : 0;
            timeSlowCount.text = $"x{count}";
            // Disable while another Time Slow is already counting down so the player can't
            // stack the effect for less time, and disable when out of charges.
            bool active = game != null && game.IsTimeSlowActive;
            timeSlowButton.interactable = count > 0 && !active;
        }

        void OnTimeSlowClicked()
        {
            if (game == null) return;
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            bool used = game.TryActivateTimeSlow();
            if (!used) FlashCombo(MergEraLocale.Get("flash.time_slow_not_ready"));
        }

        void BuildHammerButton()
        {
            var def = Boosters.Find(Boosters.Hammer);
            Color tint = def != null ? def.iconColor : MergEraStyle.Warning;

            var go = new GameObject("HammerButton");
            go.transform.SetParent(hudRoot, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            // Stack: Magic Merge → Time Slow → Hammer (top of column).
            rt.anchoredPosition = new Vector2(-30f, FooterHeight + 36f + (110f + 24f) * 2);
            rt.sizeDelta = new Vector2(110f, 110f);

            hammerBg = MergEraStyle.SetRoundedBg(go, MergEraStyle.CornerButton, tint);
            MergEraStyle.AddShadow(hammerBg, 0.22f, -4f);

            hammerButton = go.AddComponent<Button>();
            hammerButton.targetGraphic = hammerBg;
            hammerButton.onClick.AddListener(OnHammerClicked);
            MergEraStyle.StyleButton(hammerButton, tint);
            go.AddComponent<UIButtonPress>();

            // "H" glyph for the icon (TMP / sprite swap later).
            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(go.transform, false);
            var iconRt = iconGo.AddComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = new Vector2(0, 18);
            iconRt.offsetMax = new Vector2(0, 0);
            var iconTxt = iconGo.AddComponent<Text>();
            iconTxt.text = "H";
            iconTxt.font = font;
            iconTxt.fontSize = 64;
            iconTxt.fontStyle = FontStyle.Bold;
            iconTxt.alignment = TextAnchor.MiddleCenter;
            iconTxt.color = MergEraStyle.ButtonText(tint);
            iconTxt.raycastTarget = false;
            var hammerSprite = Boosters.IconFor(Boosters.Hammer);
            if (hammerSprite != null)
            {
                iconTxt.enabled = false;
                BuildButtonIconImage(go.transform, hammerSprite);
            }

            var countGo = new GameObject("Count");
            countGo.transform.SetParent(go.transform, false);
            var countRt = countGo.AddComponent<RectTransform>();
            countRt.anchorMin = new Vector2(0f, 0f);
            countRt.anchorMax = new Vector2(1f, 0f);
            countRt.pivot = new Vector2(0.5f, 0f);
            countRt.anchoredPosition = new Vector2(0, 6);
            countRt.sizeDelta = new Vector2(0, 24);
            hammerCount = countGo.AddComponent<Text>();
            hammerCount.text = "x0";
            hammerCount.font = font;
            hammerCount.fontSize = 20;
            hammerCount.fontStyle = FontStyle.Bold;
            hammerCount.alignment = TextAnchor.LowerCenter;
            hammerCount.color = Color.white;
            hammerCount.raycastTarget = false;

            // Center-screen hint that appears only while the hammer is armed, telling the
            // player what to do next.
            hammerArmedHint = MakeText("HammerArmedHint", "Tap a piece to upgrade it",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, 320f), TextAnchor.MiddleCenter, 32);
            hammerArmedHint.color = MergEraStyle.Warning;
            hammerArmedHint.fontStyle = FontStyle.Bold;
            hammerArmedHint.rectTransform.sizeDelta = new Vector2(800, 60);
            MergEraStyle.AddShadow(hammerArmedHint, 0.6f);
            hammerArmedHint.gameObject.SetActive(false);

            RefreshHammerButton();
        }

        void RefreshHammerButton()
        {
            if (hammerCount == null || hammerButton == null) return;
            int count = profile != null ? profile.GetBoosterCount(Boosters.Hammer) : 0;
            hammerCount.text = $"x{count}";
            // Always interactable when there are charges — even while armed (tap to disarm).
            hammerButton.interactable = count > 0;
        }

        void OnHammerClicked()
        {
            if (game == null) return;
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            game.ToggleHammerArm();
        }

        void HandleHammerArmedChanged(bool armed)
        {
            if (hammerArmedHint != null) hammerArmedHint.gameObject.SetActive(armed);
            // Pulse the button while armed so the player knows they're in "pick a target" mode.
            if (hammerBg == null) return;
            if (armed)
            {
                if (hammerBg.gameObject.GetComponent<UIPulse>() == null)
                {
                    var pulse = hammerBg.gameObject.AddComponent<UIPulse>();
                    pulse.minScale = 0.96f;
                    pulse.maxScale = 1.10f;
                    pulse.period = 0.6f;
                }
            }
            else
            {
                var pulse = hammerBg.gameObject.GetComponent<UIPulse>();
                if (pulse != null)
                {
                    Destroy(pulse);
                    hammerBg.transform.localScale = Vector3.one;
                }
            }
        }

        /// Pulse the Time Slow button while the effect is active, restore on expire.
        void HandleTimeSlowActive(bool active)
        {
            RefreshTimeSlowButton();
            if (timeSlowBg == null) return;
            if (active)
            {
                // Add a pulse component for the duration; remove it when the effect ends.
                if (timeSlowBg.gameObject.GetComponent<UIPulse>() == null)
                {
                    var pulse = timeSlowBg.gameObject.AddComponent<UIPulse>();
                    pulse.minScale = 0.96f;
                    pulse.maxScale = 1.08f;
                    pulse.period = 0.7f;
                }
            }
            else
            {
                var pulse = timeSlowBg.gameObject.GetComponent<UIPulse>();
                if (pulse != null)
                {
                    Destroy(pulse);
                    timeSlowBg.transform.localScale = Vector3.one;
                }
            }
        }

        void BuildHouseButton()
        {
            // Compact house pictogram in the bottom-left of the footer band.
            var go = new GameObject("HouseButton");
            go.transform.SetParent(hudRoot, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(32, 52);
            rt.sizeDelta = new Vector2(128, 128);

            Color tileColor = MergEraStyle.PrimaryDark.With(0.96f);
            var bg = MergEraStyle.SetRoundedBg(go, MergEraStyle.CornerButton, tileColor);
            MergEraStyle.AddShadow(bg, 0.22f, -4f);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(OpenHousePanel);
            MergEraStyle.StyleButton(btn, tileColor);
            go.AddComponent<UIButtonPress>();

            houseButtonBody = MakeChildImage(go.transform, "Body",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 62), new Vector2(104, 104));
            houseButtonBody.sprite = CurrentHouseSprite();
            houseButtonBody.preserveAspect = true;
            houseButtonBody.color = Color.white;
            houseButtonBody.raycastTarget = false;

            houseButtonRoof = null;
            houseButtonDoor = null;

            var labelGo = new GameObject("HouseButtonLabel");
            labelGo.transform.SetParent(go.transform, false);
            var labelRt = labelGo.AddComponent<RectTransform>();
            labelRt.anchorMin = new Vector2(0f, 0f);
            labelRt.anchorMax = new Vector2(1f, 0f);
            labelRt.pivot = new Vector2(0.5f, 0f);
            labelRt.anchoredPosition = new Vector2(0f, 8f);
            labelRt.sizeDelta = new Vector2(0f, 24f);
            houseButtonLabel = labelGo.AddComponent<Text>();
            houseButtonLabel.text = "BASE";
            houseButtonLabel.font = font;
            houseButtonLabel.fontSize = 18;
            houseButtonLabel.fontStyle = FontStyle.Bold;
            houseButtonLabel.alignment = TextAnchor.LowerCenter;
            houseButtonLabel.color = Color.white;
            MergEraStyle.FitText(houseButtonLabel, 12);
            houseButtonLabel.raycastTarget = false;
        }

        Image MakeChildImage(Transform parent, string name,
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

        void OpenHousePanel()
        {
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            if (housePanel == null) housePanel = FindAnyObjectByType<HousePanel>();
            if (housePanel != null) housePanel.Show();
        }

        void OnPauseClicked()
        {
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            if (settingsPanel == null) settingsPanel = FindAnyObjectByType<SettingsPanel>();
            if (settingsPanel != null) settingsPanel.Show();
        }

        void OnGemShopClicked()
        {
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            if (gemStorePanel == null) gemStorePanel = FindAnyObjectByType<GemStorePanel>();
            if (gemStorePanel != null) gemStorePanel.Show();
        }

        void OnMapClicked()
        {
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            if (levelMapPanel == null) levelMapPanel = FindAnyObjectByType<LevelMapPanel>();
            if (levelMapPanel != null) levelMapPanel.Show();
        }

        GameObject BuildCornerButton(string name, Vector2 anchor, Vector2 pos, string label, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(hudRoot, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(78, 78);

            var bg = MergEraStyle.SetRoundedBg(go, MergEraStyle.CornerButton, color);
            MergEraStyle.AddShadow(bg, 0.20f, -4f);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(onClick);
            MergEraStyle.StyleButton(btn, color);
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
            t.fontSize = label.Length > 1 ? 26 : 44;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = MergEraStyle.ButtonText(color);
            MergEraStyle.FitText(t, label.Length > 1 ? 16 : 28);
            t.raycastTarget = false;

            var iconSprite = label == "II" ? MergEraUIArt.Pause : (label == "MAP" ? MergEraUIArt.Map : null);
            if (iconSprite != null)
            {
                t.enabled = false;
                var iconGo = new GameObject("IconImage");
                iconGo.transform.SetParent(go.transform, false);
                var iconRt = iconGo.AddComponent<RectTransform>();
                iconRt.anchorMin = Vector2.zero;
                iconRt.anchorMax = Vector2.one;
                iconRt.offsetMin = new Vector2(13f, 13f);
                iconRt.offsetMax = new Vector2(-13f, -13f);
                var icon = iconGo.AddComponent<Image>();
                icon.sprite = iconSprite;
                icon.color = Color.white;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
            }
            return go;
        }

        /// Red dot pinned to the corner of the pause button — flagged on whenever the player
        /// has at least one achievement reward ready to claim inside Settings → Achievements.
        void BuildPauseBadge(GameObject pauseGo)
        {
            if (pauseGo == null) return;
            pauseBadge = new GameObject("AchievementBadge");
            pauseBadge.transform.SetParent(pauseGo.transform, false);
            var rt = pauseBadge.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(-4f, -4f);
            rt.sizeDelta = new Vector2(28f, 28f);
            MergEraStyle.SetRoundedBg(pauseBadge, MergEraStyle.CornerPill, MergEraStyle.Danger);
            pauseBadge.AddComponent<UIPulse>();
            pauseBadge.SetActive(false);
        }

        void RefreshPauseBadge()
        {
            if (pauseBadge == null) return;
            bool show = profile != null && profile.HasUnclaimedAchievement();
            if (pauseBadge.activeSelf != show) pauseBadge.SetActive(show);
        }

        void HandleHouseStageChanged(int newStage)
        {
            RefreshHouseButton();
        }

        void RefreshHouseButton()
        {
            if (profile == null) return;
            if (houseButtonBody != null)
            {
                houseButtonBody.sprite = CurrentHouseSprite();
                houseButtonBody.color = Color.white;
                houseButtonBody.preserveAspect = true;
            }
            if (houseButtonRoof != null) houseButtonRoof.color = Color.white.With(0.95f);
            if (houseButtonDoor != null) houseButtonDoor.color = MergEraStyle.PrimaryDark;
            if (houseButtonLabel != null) houseButtonLabel.text = "BASE";
        }

        Sprite CurrentHouseSprite()
        {
            int stage = profile != null ? profile.data.houseStage : 0;
            var stageSprite = MergEraUIArt.HouseStageSprite(stage);
            if (stageSprite != null) return stageSprite;
            if (MergEraUIArt.Lair != null) return MergEraUIArt.Lair;
            return MergeSprites.RoundedRect(MergEraStyle.CornerSmall);
        }

        Text MakeText(string name, string content,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, TextAnchor align, int size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(hudRoot, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(700, 100);

            var t = go.AddComponent<Text>();
            t.text = content;
            t.font = font;
            t.fontSize = size;
            t.color = MergEraStyle.TextPrimary;
            t.alignment = align;
            MergEraStyle.FitText(t, Mathf.Max(14, size - 18));
            t.raycastTarget = false;
            return t;
        }

        Image MakeDot(string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, float size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(hudRoot, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(size, size);

            var img = go.AddComponent<Image>();
            img.sprite = MergeSprites.RoundedRect(18);
            img.type = Image.Type.Sliced;
            img.color = Color.gray;
            img.preserveAspect = false;
            img.raycastTarget = false;
            return img;
        }

        // ===== State sync =====

        public void SetScore(int s)
        {
            if (scoreText == null) return;
            scoreText.text = s.ToString("N0");
            int length = scoreText.text.Length;
            scoreText.resizeTextMaxSize = length <= 5 ? 70 : length <= 7 ? 62 : 54;
            scoreText.resizeTextMinSize = 34;
        }

        public void SetCoins(int c) { if (coinsText != null) coinsText.text = c.ToString("N0"); }
        public void SetGems(int g) { if (gemsText != null) gemsText.text = g.ToString("N0"); }

        public void SetEra(Era e)
        {
            if (eraText != null) eraText.text = FormatEra(e);
        }

        public void SetNext(MergeObjectData data)
        {
            if (data == null) return;
            string label = MergEraStyle.MergeValueLabel(data);
            Color face = MergEraStyle.TileFace(data);
            Sprite sprite = MergEraUIArt.MergeObjectSprite(data);
            if (nextLabelText != null)
            {
                nextLabelText.text = $"{MergEraLocale.Get("hud.next").ToUpperInvariant()} · {NextDisplayName(data)}";
            }
            if (nextText != null)
            {
                nextText.text = label;
                nextText.color = sprite != null ? Color.white : MergEraStyle.TileText(face);
                nextText.resizeTextMaxSize = sprite != null ? Mathf.Min(22, HudTileFontSize(label)) : HudTileFontSize(label);
                nextText.resizeTextMinSize = sprite != null ? 14 : Mathf.Max(22, nextText.resizeTextMaxSize - 18);
            }
            if (nextFrame != null)
            {
                nextFrame.color = MergEraStyle.TileBorder(face);
            }
            if (nextDot != null)
            {
                nextDot.sprite = MergeSprites.RoundedRect(18);
                nextDot.color = face;
                nextDot.preserveAspect = false;
            }
            if (nextIcon != null)
            {
                nextIcon.sprite = sprite;
                nextIcon.enabled = sprite != null;
                nextIcon.color = Color.white;
                nextIcon.preserveAspect = true;
            }
        }

        static string NextDisplayName(MergeObjectData data)
        {
            if (data == null) return "";
            if (!string.IsNullOrEmpty(data.displayName)) return data.displayName;
            return MergEraStyle.MergeObjectNameForLevel(data.level);
        }

        void RefreshChallengeUI()
        {
            if (game == null) return;
            var challenge = game.CurrentChallenge;
            if (challenge == null) return;

            if (challengeText != null) challengeText.text = MergEraLocale.Format("hud.level_short_format", challenge.levelNumber).ToUpperInvariant();
            if (movesText != null)
            {
                int remaining = game.MovesRemaining;
                movesText.text = MergEraLocale.Format("hud.moves_format", remaining);
                movesText.color = remaining <= 3 ? MergEraStyle.Danger : MergEraStyle.TextPrimary;
                // Heartbeat: each time moves drop while in the danger zone, pulse the label.
                // Tension cue without being noisy — only fires on actual decrement.
                if (remaining < lastSeenMovesRemaining && remaining <= 3 && remaining > 0)
                {
                    if (movesPulseRoutine != null) StopCoroutine(movesPulseRoutine);
                    movesPulseRoutine = StartCoroutine(MovesPulseRoutine());
                }
                lastSeenMovesRemaining = remaining;
            }
            if (goalText != null)
            {
                goalText.text = BuildGoalProgressText(challenge);
                if (GoalProgressAdvanced()) PulseGoalText();
            }
            // Single-fire "ALMOST!" callout the first time the player is 1 step from
            // finishing any sub-goal. Reusing levelUpText keeps the screen real-estate.
            if (!almostDoneFired && IsOneStepFromGoal(challenge))
            {
                almostDoneFired = true;
                FlashLevelUp(MergEraLocale.Get("flash.almost"));
            }
        }

        bool IsOneStepFromGoal(MergEraLevelDefinition c)
        {
            if (c == null || game == null) return false;
            if (c.HasTileGoal    && c.targetTileCount   - game.TargetTileProgress  == 1) return true;
            if (c.HasMergeGoal   && c.targetMerges      - game.MergesMade          == 1) return true;
            if (c.HasBlockerGoal && c.targetBlockerClears - game.BlockersCleared   == 1) return true;
            if (c.HasComboGoal   && c.targetCombo       - game.BestComboThisLevel  == 1) return true;
            return false;
        }

        /// True iff at least one tracked goal value increased since the last refresh. The
        /// snapshot updates regardless so we don't double-fire on subsequent refreshes.
        bool GoalProgressAdvanced()
        {
            if (game == null) return false;
            int tile    = game.TargetTileProgress;
            int merge   = game.MergesMade;
            int combo   = game.BestComboThisLevel;
            int score   = game.score;
            int blocker = game.BlockersCleared;

            bool advanced =
                tile    > lastSeenTileProgress ||
                merge   > lastSeenMerges ||
                combo   > lastSeenBestCombo ||
                blocker > lastSeenBlockers ||
                // Score climbs constantly, so only treat large jumps (≥ 5% of the score goal)
                // as "progress" — otherwise every merge would pulse the text and the signal
                // would lose meaning.
                (score > lastSeenScore && ScoreCrossedMilestone(score));

            lastSeenTileProgress = tile;
            lastSeenMerges = merge;
            lastSeenBestCombo = combo;
            lastSeenScore = score;
            lastSeenBlockers = blocker;
            return advanced;
        }

        bool ScoreCrossedMilestone(int score)
        {
            var c = game?.CurrentChallenge;
            if (c == null || !c.HasScoreGoal || c.targetScore <= 0) return false;
            int step = Mathf.Max(50, c.targetScore / 20); // ~20 milestones across the goal
            return score / step > lastSeenScore / step;
        }

        void PulseGoalText()
        {
            if (goalText == null) return;
            if (goalPulseRoutine != null) StopCoroutine(goalPulseRoutine);
            goalPulseRoutine = StartCoroutine(GoalPulseRoutine());
        }

        IEnumerator MovesPulseRoutine()
        {
            const float upDuration = 0.08f;
            const float downDuration = 0.22f;
            float peakScale = 1.30f;
            float t = 0f;
            while (t < upDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / upDuration);
                movesText.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, peakScale, k);
                yield return null;
            }
            t = 0f;
            while (t < downDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / downDuration);
                movesText.rectTransform.localScale = Vector3.one * Mathf.Lerp(peakScale, 1f, k);
                yield return null;
            }
            movesText.rectTransform.localScale = Vector3.one;
            movesPulseRoutine = null;
        }

        IEnumerator GoalPulseRoutine()
        {
            const float upDuration = 0.10f;
            const float downDuration = 0.30f;
            Color baseColor = MergEraStyle.TextSecondary;
            Color hitColor  = MergEraStyle.Success;
            float baseScale = 1f;
            float peakScale = 1.18f;

            float t = 0f;
            while (t < upDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / upDuration);
                goalText.rectTransform.localScale = Vector3.one * Mathf.Lerp(baseScale, peakScale, k);
                goalText.color = Color.Lerp(baseColor, hitColor, k);
                yield return null;
            }
            t = 0f;
            while (t < downDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / downDuration);
                goalText.rectTransform.localScale = Vector3.one * Mathf.Lerp(peakScale, baseScale, k);
                goalText.color = Color.Lerp(hitColor, baseColor, k);
                yield return null;
            }
            goalText.rectTransform.localScale = Vector3.one;
            goalText.color = baseColor;
            goalPulseRoutine = null;
        }

        string BuildGoalProgressText(MergEraLevelDefinition challenge)
        {
            string text = "";
            if (challenge.HasBlockerGoal)
            {
                int current = Mathf.Min(game.BlockersCleared, challenge.targetBlockerClears);
                text = AppendGoal(text, $"❄ {current}/{challenge.targetBlockerClears}");
            }
            if (challenge.HasTileGoal)
            {
                int current = Mathf.Min(game.TargetTileProgress, challenge.targetTileCount);
                text = AppendGoal(text, $"{MergEraStyle.MergeValueLabelForLevel(challenge.targetTileLevel)} {current}/{challenge.targetTileCount}");
            }
            if (challenge.HasMergeGoal)
            {
                int current = Mathf.Min(game.MergesMade, challenge.targetMerges);
                text = AppendGoal(text, MergEraLocale.Format("hud.goal_merges_format", current, challenge.targetMerges));
            }
            if (challenge.HasComboGoal)
            {
                int current = Mathf.Min(game.BestComboThisLevel, challenge.targetCombo);
                text = AppendGoal(text, MergEraLocale.Format("hud.goal_combo_format", current, challenge.targetCombo));
            }
            if (challenge.HasScoreGoal)
            {
                int current = Mathf.Min(game.score, challenge.targetScore);
                text = AppendGoal(text, MergEraLocale.Format("hud.goal_score_format", current, challenge.targetScore));
            }
            return string.IsNullOrEmpty(text) ? challenge.ShortGoalText() : text;
        }

        static string AppendGoal(string existing, string next)
        {
            return string.IsNullOrEmpty(existing) ? next : $"{existing}  ·  {next}";
        }

        static int HudTileFontSize(string label)
        {
            int length = string.IsNullOrEmpty(label) ? 1 : label.Length;
            if (length <= 2) return 46;
            if (length <= 4) return 40;
            if (length <= 5) return 34;
            return 30;
        }

        void RefreshProfileUI()
        {
            if (profile == null) return;
            if (levelText != null) levelText.text = MergEraLocale.Format("flash.lv_format", profile.data.level);
            SetCoins(profile.data.coins);
            SetGems(profile.data.gems);
            HandleXpChanged(profile.data.xpIntoLevel);
        }

        void HandleXpChanged(int xpIntoLevel)
        {
            if (profile == null) return;
            int needed = profile.XpRequiredForNextLevel();
            SetXpProgress(needed > 0 ? (float)xpIntoLevel / needed : 0f);
            if (xpBarText != null) xpBarText.text = MergEraLocale.Format("hud.xp_format", xpIntoLevel, needed);
            if (levelText != null) levelText.text = MergEraLocale.Format("flash.lv_format", profile.data.level);
        }

        void SetXpProgress(float progress)
        {
            float p = Mathf.Clamp01(progress);
            if (xpBarFill != null) xpBarFill.enabled = p > 0.001f;
            if (xpBarFillRect == null) return;

            float trackWidth = xpBarTrackRect != null && xpBarTrackRect.rect.width > 1f
                ? xpBarTrackRect.rect.width
                : xpBarTrackWidth;
            float width = trackWidth * p;
            if (p > 0f) width = Mathf.Max(22f, width);
            xpBarFillRect.sizeDelta = new Vector2(width, xpBarFillRect.sizeDelta.y);
        }

        void HandleLevelUp(int newLevel, int coinReward)
        {
            if (levelText != null) levelText.text = MergEraLocale.Format("flash.lv_format", newLevel);
            FlashLevelUp(MergEraLocale.Format("flash.level_up_format", coinReward));
        }

        void HandleBoosterGifted(string boosterId, int amount)
        {
            var def = Boosters.Find(boosterId);
            string boosterName = def != null ? def.name : boosterId;
            FlashLevelUp(MergEraLocale.Format("flash.booster_gift_format", amount, boosterName));
        }

        void HandleMerged(MergeObjectData data, int comboLength)
        {
            if (comboLength >= 2) FlashCombo(MergEraLocale.Format("flash.combo_format", comboLength), comboLength);
        }

        void FlashCombo(string msg, int comboLength = 2)
        {
            if (comboText == null) return;
            comboText.text = msg;
            // Color + scale escalate with combo size so a 5-chain feels visually different
            // from a 2-chain. This is the cheapest "addictive" signal we can add without
            // touching audio or particles.
            Color c;
            float scale;
            if      (comboLength >= 6) { c = new Color(1f, 0.30f, 0.85f); scale = 1.45f; } // magenta — huge
            else if (comboLength >= 5) { c = new Color(1f, 0.20f, 0.30f); scale = 1.30f; } // red
            else if (comboLength >= 4) { c = new Color(1f, 0.50f, 0.20f); scale = 1.18f; } // orange
            else if (comboLength >= 3) { c = new Color(1f, 0.70f, 0.25f); scale = 1.08f; } // amber
            else                       { c = new Color(1f, 0.85f, 0.30f); scale = 1.00f; } // gold
            c.a = comboText.color.a;
            comboText.color = c;
            comboText.rectTransform.localScale = Vector3.one * scale;

            if (comboFade != null) StopCoroutine(comboFade);
            comboFade = StartCoroutine(ComboPopRoutine(comboText, 1.0f, scale));
        }

        /// FadeRoutine + a quick scale-up overshoot so the combo text "pops" before settling.
        /// Higher combo levels overshoot more, reinforcing the magnitude of the chain.
        IEnumerator ComboPopRoutine(Text label, float duration, float targetScale)
        {
            const float popDuration = 0.12f;
            float popPeak = targetScale * 1.18f;
            SetAlpha(label, 1f);
            float t = 0f;
            while (t < popDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / popDuration);
                float s = Mathf.Lerp(popPeak, targetScale, k);
                label.rectTransform.localScale = Vector3.one * s;
                yield return null;
            }
            label.rectTransform.localScale = Vector3.one * targetScale;

            float holdT = duration * 0.5f;
            t = 0f;
            while (t < holdT) { t += Time.deltaTime; yield return null; }
            t = 0f;
            float fadeT = duration - holdT;
            while (t < fadeT)
            {
                t += Time.deltaTime;
                SetAlpha(label, 1f - (t / fadeT));
                yield return null;
            }
            SetAlpha(label, 0f);
            label.rectTransform.localScale = Vector3.one;
        }

        void FlashLevelUp(string msg)
        {
            if (levelUpText == null) return;
            levelUpText.text = msg;
            if (levelUpFade != null) StopCoroutine(levelUpFade);
            levelUpFade = StartCoroutine(FadeRoutine(levelUpText, 1.6f));
        }

        IEnumerator FadeRoutine(Text label, float duration)
        {
            SetAlpha(label, 1f);
            float holdT = duration * 0.5f;
            float t = 0f;
            while (t < holdT) { t += Time.deltaTime; yield return null; }
            t = 0f;
            float fadeT = duration - holdT;
            while (t < fadeT)
            {
                t += Time.deltaTime;
                SetAlpha(label, 1f - (t / fadeT));
                yield return null;
            }
            SetAlpha(label, 0f);
        }

        static void SetAlpha(Text t, float a)
        {
            if (t == null) return;
            var c = t.color;
            c.a = a;
            t.color = c;
        }

        void HandleRestart()
        {
            // Zero the goal-progress snapshot before the first RefreshChallengeUI of the new
            // run so we don't pulse on the initial 0/N readout.
            lastSeenTileProgress = 0;
            lastSeenMerges = 0;
            lastSeenBestCombo = 0;
            lastSeenScore = 0;
            lastSeenBlockers = 0;
            lastSeenMovesRemaining = int.MaxValue;
            almostDoneFired = false;
            if (movesPulseRoutine != null) { StopCoroutine(movesPulseRoutine); movesPulseRoutine = null; }
            if (movesText != null) movesText.rectTransform.localScale = Vector3.one;
            if (goalPulseRoutine != null) { StopCoroutine(goalPulseRoutine); goalPulseRoutine = null; }
            if (goalText != null) { goalText.rectTransform.localScale = Vector3.one; goalText.color = MergEraStyle.TextSecondary; }

            // Reset visible state on a new run; the panel owns the recap.
            SetScore(0);
            SetEra(Era.Prehistory);
            RefreshChallengeUI();
            if (xpBarFill != null) HandleXpChanged(profile != null ? profile.data.xpIntoLevel : 0);
            if (comboText != null)
            {
                SetAlpha(comboText, 0f);
                comboText.rectTransform.localScale = Vector3.one;
            }
            if (levelUpText != null) SetAlpha(levelUpText, 0f);
        }

        static string FormatEra(Era e)
        {
            int eraIndex = Mathf.Clamp((int)e, 0, MergEraLevelCatalog.EraCount - 1);
            return MergEraLocale.Get($"era.{eraIndex}_name");
        }
    }
}
