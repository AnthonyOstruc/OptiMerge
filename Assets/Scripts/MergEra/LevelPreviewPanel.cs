using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MergEra
{
    /// Candy-Crush-style level preview. Opened from the LevelMap when the player taps a
    /// node. Shows what the level is, the goal, moves, current stars, and the coin reward.
    /// PLAY consumes a life and starts the challenge; the gem chip on the chrome opens the
    /// gem store if the player wants more resources first.
    public class LevelPreviewPanel : MonoBehaviour
    {
        public MergeGameManager game;
        public PlayerProfile profile;

        Canvas canvas;
        GameObject root;
        Font font;

        Text eraBadgeText;
        Text titleText;
        Text subtitleText;
        Text goalText;
        Text movesText;
        Text rewardText;
        Text starsText;
        Image nodeIcon;
        Text nodeNumberText;
        Button playButton;
        Text playLabel;
        Transform modifierRow;
        Transform boosterRow;

        // Per-show selection state (cleared every time the preview opens).
        readonly HashSet<string> activeBoosters = new HashSet<string>();
        readonly Dictionary<string, Image> boosterBorders = new Dictionary<string, Image>();
        readonly Dictionary<string, Image> boosterChips = new Dictionary<string, Image>();
        readonly Dictionary<string, Text> boosterCostLabels = new Dictionary<string, Text>();
        readonly Dictionary<string, Image> boosterStatusBgs = new Dictionary<string, Image>();
        readonly Dictionary<string, Button> boosterButtons = new Dictionary<string, Button>();

        int pendingLevel;
        bool isOpen;
        float resumeTimeScale = 1f;

        void Start()
        {
            if (game == null) game = FindAnyObjectByType<MergeGameManager>();
            if (profile == null) profile = PlayerProfile.Instance != null ? PlayerProfile.Instance : FindAnyObjectByType<PlayerProfile>();
            BuildCanvas();
            BuildLayout();
            Hide();
            if (profile != null) profile.OnBoosterInventoryChanged += HandleInventoryChanged;
        }

        void OnDestroy()
        {
            if (profile != null) profile.OnBoosterInventoryChanged -= HandleInventoryChanged;
        }

        void HandleInventoryChanged()
        {
            if (isOpen)
            {
                RefreshBoosterVisuals();
                UpdatePlayLabel();
            }
        }

        public void Show(int levelNumber)
        {
            pendingLevel = Mathf.Clamp(levelNumber, 1, MergEraLevelCatalog.MaxLevel);
            // Booster selection resets every time the preview is opened — the player can't
            // accidentally buy a booster they toggled days ago.
            activeBoosters.Clear();
            if (!isOpen)
            {
                resumeTimeScale = Time.timeScale == 0f ? 1f : Time.timeScale;
                Time.timeScale = 0f;
                isOpen = true;
            }
            if (root != null) root.SetActive(true);
            Refresh();
        }

        public void Hide()
        {
            if (isOpen)
            {
                Time.timeScale = resumeTimeScale;
                isOpen = false;
            }
            if (root != null) root.SetActive(false);
        }

        void Refresh()
        {
            if (profile == null) return;
            var level = MergEraLevelCatalog.Get(pendingLevel);

            if (eraBadgeText != null) eraBadgeText.text = MergEraLevelCatalog.EraNameForLevel(level.levelNumber).ToUpperInvariant();
            if (titleText != null) titleText.text = MergEraLocale.Format("level_preview.title_format", level.levelNumber);
            if (subtitleText != null) subtitleText.text = level.title;

            if (nodeNumberText != null) nodeNumberText.text = level.levelNumber.ToString();
            if (nodeIcon != null)
            {
                int stars = profile.GetChallengeStars(level.levelNumber);
                Color tint;
                if (stars >= 3) tint = MergEraStyle.Success;
                else if (stars >= 1) tint = MergEraStyle.Gold;
                else tint = MergEraStyle.Primary;
                nodeIcon.color = tint;
            }

            if (goalText != null) goalText.text = level.ShortGoalText();
            if (movesText != null) movesText.text = $"{level.moveLimit} moves";

            if (rewardText != null)
            {
                rewardText.text = $"+{level.coinReward:N0} coins";
            }

            if (starsText != null)
            {
                int s = profile.GetChallengeStars(level.levelNumber);
                starsText.text = StarsLabel(s);
                starsText.color = s > 0 ? MergEraStyle.Gold : MergEraStyle.TextMuted;
            }

            if (playButton != null)
            {
                bool unlocked = profile.IsChallengeUnlocked(level.levelNumber);
                playButton.interactable = unlocked;
                if (playLabel != null) playLabel.text = unlocked ? "PLAY" : "LOCKED";
            }

            BuildModifierBadges(level);
            RefreshBoosterVisuals();
            UpdatePlayLabel();
        }

        void BuildModifierBadges(MergEraLevelDefinition level)
        {
            if (modifierRow == null) return;

            // Clear previous badges before re-rendering.
            for (int i = modifierRow.childCount - 1; i >= 0; i--)
            {
                var child = modifierRow.GetChild(i);
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }

            if (!level.HasAnyModifier && !level.IsPuzzle) return;

            // Puzzle badge sits first so the player notices the mode before the modifier list.
            if (level.IsPuzzle) BuildBadge("PUZZLE", MergEraStyle.Gem);

            if (level.maxSpawnTier > 0)
            {
                string label = $"Spawn ≤ {MergEraStyle.MergeValueLabelForLevel(level.maxSpawnTier)}";
                BuildBadge(label, MergEraStyle.Primary);
            }
            if (level.fallSpeedMultiplier > 1.05f)
            {
                int pct = Mathf.RoundToInt((level.fallSpeedMultiplier - 1f) * 100f);
                BuildBadge($"+{pct}% gravity", MergEraStyle.Warning);
            }
            if (level.disableChaosSwap) BuildBadge("No Chaos Swap", MergEraStyle.Accent);
            if (level.disableDestroy) BuildBadge("No Destroy", MergEraStyle.Danger);
        }

        void BuildBoosterChip(BoosterDefinition def)
        {
            var go = new GameObject($"Booster_{def.id}");
            go.transform.SetParent(boosterRow, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(252f, 230f);

            var border = MergEraStyle.SetRoundedBg(go, MergEraStyle.CornerButton, def.iconColor.With(0.38f));
            MergEraStyle.AddShadow(border, 0.2f, -4f);
            boosterBorders[def.id] = border;

            var surface = new GameObject("Surface");
            surface.transform.SetParent(go.transform, false);
            var surfaceRt = surface.AddComponent<RectTransform>();
            surfaceRt.anchorMin = Vector2.zero;
            surfaceRt.anchorMax = Vector2.one;
            surfaceRt.offsetMin = new Vector2(7, 7);
            surfaceRt.offsetMax = new Vector2(-7, -7);
            var surfaceImg = MergEraStyle.SetRoundedBg(surface, MergEraStyle.CornerButton, MergEraStyle.BgElevated.With(0.96f));
            surfaceImg.raycastTarget = false;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = border;
            btn.onClick.AddListener(() => OnBoosterToggled(def.id));
            MergEraStyle.StyleButton(btn, def.iconColor.With(0.38f));
            boosterButtons[def.id] = btn;
            go.AddComponent<UIButtonPress>();

            boosterChips[def.id] = surfaceImg;

            var iconTile = new GameObject("IconTile");
            iconTile.transform.SetParent(surface.transform, false);
            var iconTileRt = iconTile.AddComponent<RectTransform>();
            iconTileRt.anchorMin = new Vector2(0.5f, 1f);
            iconTileRt.anchorMax = new Vector2(0.5f, 1f);
            iconTileRt.pivot = new Vector2(0.5f, 1f);
            iconTileRt.anchoredPosition = new Vector2(0, -12);
            iconTileRt.sizeDelta = new Vector2(94, 94);
            var iconTileImg = iconTile.AddComponent<Image>();
            iconTileImg.sprite = MergeSprites.Circle;
            iconTileImg.color = def.iconColor.With(0.16f);
            iconTileImg.raycastTarget = false;

            var icon = new GameObject("Icon");
            icon.transform.SetParent(iconTile.transform, false);
            var iconRt = icon.AddComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = new Vector2(14, 14);
            iconRt.offsetMax = new Vector2(-14, -14);
            var iconImg = icon.AddComponent<Image>();
            var iconSprite = Boosters.IconFor(def.id);
            iconImg.sprite = iconSprite != null ? iconSprite : MergeSprites.Circle;
            iconImg.color = iconSprite != null ? Color.white : def.iconColor;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            var nameLabel = MakeTextLocal(surface.transform, "Name", def.name,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -110), TextAnchor.UpperCenter, 25, new Vector2(226, 34));
            nameLabel.color = MergEraStyle.TextPrimary;
            nameLabel.fontStyle = FontStyle.Bold;

            var descLabel = MakeTextLocal(surface.transform, "Description", def.description,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -144), TextAnchor.UpperCenter, 16, new Vector2(214, 44));
            descLabel.color = MergEraStyle.TextSecondary;
            MergEraStyle.FitText(descLabel, 11, true);

            var statusGo = new GameObject("Status");
            statusGo.transform.SetParent(surface.transform, false);
            var statusRt = statusGo.AddComponent<RectTransform>();
            statusRt.anchorMin = new Vector2(0.5f, 0f);
            statusRt.anchorMax = new Vector2(0.5f, 0f);
            statusRt.pivot = new Vector2(0.5f, 0f);
            statusRt.anchoredPosition = new Vector2(0, 14);
            statusRt.sizeDelta = new Vector2(178, 42);
            var statusBg = MergEraStyle.SetRoundedBg(statusGo, MergEraStyle.CornerSmall, MergEraStyle.Gem.With(0.9f));
            statusBg.raycastTarget = false;
            boosterStatusBgs[def.id] = statusBg;

            var costLabel = MakeTextLocal(statusGo.transform, "Cost", $"{def.gemCost} GEMS",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, TextAnchor.MiddleCenter, 18, Vector2.zero);
            costLabel.color = Color.white;
            costLabel.fontStyle = FontStyle.Bold;
            boosterCostLabels[def.id] = costLabel;
        }

        // Local MakeText that takes its own parent — the standard MakeText already does that.
        // Kept inlined for clarity in the booster builder.
        Text MakeTextLocal(Transform parent, string name, string content,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, TextAnchor align, int size, Vector2 sizeDelta)
        {
            return MakeText(parent, name, content, anchorMin, anchorMax, pivot, anchoredPos, align, size, sizeDelta);
        }

        void OnBoosterToggled(string id)
        {
            var def = Boosters.Find(id);
            if (def == null) return;
            if (profile == null) profile = PlayerProfile.Instance;
            if (profile == null) return;

            if (activeBoosters.Contains(id))
            {
                activeBoosters.Remove(id);
            }
            else
            {
                // Compute the gem cost of EVERY booster about to be active that isn't covered
                // by inventory — we only need to afford the unowned ones.
                int needed = 0;
                if (profile.GetBoosterCount(id) <= 0) needed += def.gemCost;
                foreach (var other in activeBoosters)
                {
                    if (profile.GetBoosterCount(other) > 0) continue;
                    var otherDef = Boosters.Find(other);
                    if (otherDef != null) needed += otherDef.gemCost;
                }
                if (profile.data.gems < needed)
                {
                    if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
                    return;
                }
                activeBoosters.Add(id);
            }
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            RefreshBoosterVisuals();
            UpdatePlayLabel();
        }

        void RefreshBoosterVisuals()
        {
            if (profile == null) profile = PlayerProfile.Instance;
            foreach (var def in Boosters.All)
            {
                if (Boosters.IsIngame(def.id)) continue;
                if (!boosterChips.TryGetValue(def.id, out var chipImg)) continue;
                int owned = profile != null ? profile.GetBoosterCount(def.id) : 0;
                bool selected = activeBoosters.Contains(def.id);
                bool affordable = owned > 0 || profile == null || profile.data.gems >= def.gemCost;

                Color surfaceColor;
                Color borderColor;
                if (selected)
                {
                    surfaceColor = def.iconColor.With(0.18f);
                    borderColor = MergEraStyle.Success;
                }
                else if (!affordable)
                {
                    surfaceColor = MergEraStyle.BgElevated.With(0.58f);
                    borderColor = MergEraStyle.TextMuted.With(0.25f);
                }
                else if (owned > 0)
                {
                    surfaceColor = def.iconColor.With(0.12f);
                    borderColor = def.iconColor.With(0.7f);
                }
                else
                {
                    surfaceColor = MergEraStyle.BgElevated.With(0.96f);
                    borderColor = def.iconColor.With(0.36f);
                }
                chipImg.color = surfaceColor;

                if (boosterButtons.TryGetValue(def.id, out var button))
                {
                    button.interactable = selected || affordable;
                    MergEraStyle.StyleButton(button, borderColor);
                }

                if (boosterBorders.TryGetValue(def.id, out var border))
                {
                    border.color = borderColor;
                }

                if (boosterCostLabels.TryGetValue(def.id, out var costLabel))
                {
                    if (selected)
                    {
                        costLabel.text = "SELECTED";
                        costLabel.color = Color.white;
                    }
                    else if (owned > 0)
                    {
                        costLabel.text = $"FREE x{owned}";
                        costLabel.color = Color.white;
                    }
                    else if (affordable)
                    {
                        costLabel.text = $"{def.gemCost} GEMS";
                        costLabel.color = Color.white;
                    }
                    else
                    {
                        costLabel.text = "NO GEMS";
                        costLabel.color = Color.white;
                    }
                    MergEraStyle.FitText(costLabel, 12);
                }

                if (boosterStatusBgs.TryGetValue(def.id, out var statusBg))
                {
                    if (selected) statusBg.color = MergEraStyle.SuccessDark;
                    else if (owned > 0) statusBg.color = MergEraStyle.Success;
                    else if (affordable) statusBg.color = MergEraStyle.Gem;
                    else statusBg.color = MergEraStyle.DangerDark;
                }
            }
        }

        void UpdatePlayLabel()
        {
            if (playLabel == null) return;
            int totalGems = 0;
            int freeUses = 0;
            foreach (var id in activeBoosters)
            {
                if (profile != null && profile.GetBoosterCount(id) > 0)
                {
                    freeUses++;
                    continue;
                }
                var def = Boosters.Find(id);
                if (def != null) totalGems += def.gemCost;
            }

            if (totalGems > 0) playLabel.text = MergEraLocale.Format("level_preview.play_gems_format", totalGems);
            else if (freeUses > 0) playLabel.text = MergEraLocale.Format("level_preview.play_free_format", freeUses);
            else playLabel.text = MergEraLocale.Get("level_preview.play");
        }

        void BuildBadge(string text, Color tint)
        {
            var go = new GameObject($"Badge_{text}");
            go.transform.SetParent(modifierRow, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(210f, 54f);
            var bg = MergEraStyle.SetRoundedBg(go, MergEraStyle.CornerPill, tint.With(0.85f));
            bg.raycastTarget = false;
            MergEraStyle.AddShadow(bg, 0.18f, -3f);

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);
            var labelRt = labelGo.AddComponent<RectTransform>();
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = new Vector2(12, 0);
            labelRt.offsetMax = new Vector2(-12, 0);
            var t = labelGo.AddComponent<Text>();
            t.text = text;
            t.font = font;
            t.fontSize = 20;
            t.color = MergEraStyle.ButtonText(tint);
            t.alignment = TextAnchor.MiddleCenter;
            t.fontStyle = FontStyle.Bold;
            MergEraStyle.FitText(t, 14);
            t.raycastTarget = false;
        }

        static string StarsLabel(int stars)
        {
            int clamped = Mathf.Clamp(stars, 0, 3);
            switch (clamped)
            {
                case 0: return "☆ ☆ ☆";
                case 1: return "★ ☆ ☆";
                case 2: return "★ ★ ☆";
                default: return "★ ★ ★";
            }
        }

        void OnPlayClicked()
        {
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            int level = pendingLevel;
            // Snapshot the booster selection before Hide() clears it.
            var boosters = new List<string>(activeBoosters);
            Hide();
            // Also close the LevelMap above us, otherwise the player is dropped back into
            // the running game but the map covers the screen and they see nothing change.
            var map = FindAnyObjectByType<LevelMapPanel>();
            if (map != null) map.Hide();
            if (game != null) game.StartChallenge(level, boosters);
        }

        void OnBackClicked()
        {
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            Hide();
        }

        // ===== UI build =====

        void BuildCanvas()
        {
            var canvasGO = new GameObject("LevelPreviewPanelCanvas");
            canvasGO.transform.SetParent(transform, false);
            canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1320; // above the LevelMap canvas (1300)

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();

            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        void BuildLayout()
        {
            root = new GameObject("Root");
            root.transform.SetParent(canvas.transform, false);
            var rootRt = root.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // Backdrop catches taps and dismisses.
            var backdrop = new GameObject("Backdrop");
            backdrop.transform.SetParent(root.transform, false);
            var bdRt = backdrop.AddComponent<RectTransform>();
            bdRt.anchorMin = Vector2.zero;
            bdRt.anchorMax = Vector2.one;
            bdRt.offsetMin = Vector2.zero;
            bdRt.offsetMax = Vector2.zero;
            var bdImg = backdrop.AddComponent<Image>();
            bdImg.sprite = MergEraUIArt.ModalBackdrop != null ? MergEraUIArt.ModalBackdrop : MergeSprites.Square;
            bdImg.color = MergEraUIArt.ModalBackdrop != null ? Color.white : new Color(0f, 0f, 0f, 0.72f);
            bdImg.preserveAspect = false;
            if (MergEraUIArt.ModalBackdrop != null)
            {
                var dim = new GameObject("BackdropDim");
                dim.transform.SetParent(backdrop.transform, false);
                var dimRt = dim.AddComponent<RectTransform>();
                dimRt.anchorMin = Vector2.zero;
                dimRt.anchorMax = Vector2.one;
                dimRt.offsetMin = Vector2.zero;
                dimRt.offsetMax = Vector2.zero;
                var dimImg = dim.AddComponent<Image>();
                dimImg.sprite = MergeSprites.Square;
                dimImg.color = new Color(0f, 0f, 0f, 0.52f);
                dimImg.raycastTarget = false;
            }
            var bdBtn = backdrop.AddComponent<Button>();
            bdBtn.transition = Selectable.Transition.None;
            bdBtn.onClick.AddListener(OnBackClicked);

            // Card.
            var card = new GameObject("Card");
            card.transform.SetParent(root.transform, false);
            var cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(930, 1520);
            cardRt.anchoredPosition = Vector2.zero;
            var cardBg = card.AddComponent<Image>();
            cardBg.sprite = MergEraUIArt.DragonCardTall != null ? MergEraUIArt.DragonCardTall : MergeSprites.RoundedRect(MergEraStyle.CornerCard);
            cardBg.color = MergEraUIArt.DragonCardTall != null ? Color.white : MergEraStyle.BgSurface;
            cardBg.preserveAspect = false;
            if (MergEraUIArt.DragonCardTall == null)
                cardBg.type = Image.Type.Sliced;
            card.AddComponent<UIPopIn>();

            // Close (X).
            MakeButton(card.transform, "CloseButton", "X",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-30, -30), new Vector2(80, 80), 48,
                MergEraStyle.BgElevated, OnBackClicked);

            // Era chip — anchors the level in its world ("DRAGON HATCHERY") so the player
            // immediately knows where they are. Refresh() sets the text per level.
            var eraBadgeGo = new GameObject("EraBadge");
            eraBadgeGo.transform.SetParent(card.transform, false);
            var eraBadgeRt = eraBadgeGo.AddComponent<RectTransform>();
            eraBadgeRt.anchorMin = new Vector2(0.5f, 1f);
            eraBadgeRt.anchorMax = new Vector2(0.5f, 1f);
            eraBadgeRt.pivot = new Vector2(0.5f, 1f);
            eraBadgeRt.anchoredPosition = new Vector2(0, -40);
            // Height must be > 2 * CornerPill (56) so the 9-slice rounded BG doesn't collapse
            // into a dark bar at the bottom edge of the badge.
            eraBadgeRt.sizeDelta = new Vector2(440, 60);
            var eraBadgeBg = MergEraStyle.SetRoundedBg(eraBadgeGo, MergEraStyle.CornerPill, MergEraStyle.Accent.With(0.18f));
            eraBadgeBg.raycastTarget = false;

            var eraLabelGo = new GameObject("Label");
            eraLabelGo.transform.SetParent(eraBadgeGo.transform, false);
            var eraLabelRt = eraLabelGo.AddComponent<RectTransform>();
            eraLabelRt.anchorMin = Vector2.zero;
            eraLabelRt.anchorMax = Vector2.one;
            eraLabelRt.offsetMin = new Vector2(20, 0);
            eraLabelRt.offsetMax = new Vector2(-20, 0);
            eraBadgeText = eraLabelGo.AddComponent<Text>();
            eraBadgeText.text = "DRAGON HATCHERY";
            eraBadgeText.font = font;
            eraBadgeText.fontSize = 24;
            eraBadgeText.alignment = TextAnchor.MiddleCenter;
            eraBadgeText.color = MergEraStyle.Accent;
            eraBadgeText.fontStyle = FontStyle.Bold;
            MergEraStyle.FitText(eraBadgeText, 14);
            eraBadgeText.raycastTarget = false;

            // Title + content shifted down 50px so "LEVEL X" clears the decorative stroke
            // baked into the DragonCardTall sprite around y=80–140 from the card top.
            titleText = MakeText(card.transform, "Title", MergEraLocale.Format("level_preview.title_format", 1),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -156), TextAnchor.UpperCenter, 54, new Vector2(700, 74));
            titleText.color = MergEraStyle.TextPrimary;
            titleText.fontStyle = FontStyle.Bold;

            subtitleText = MakeText(card.transform, "Subtitle", "First Hatch",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -232), TextAnchor.UpperCenter, 31, new Vector2(700, 46));
            subtitleText.color = MergEraStyle.TextSecondary;
            subtitleText.fontStyle = FontStyle.Bold;

            // Big circular node mockup — outer ring + inner disc + number.
            var ringGo = new GameObject("Ring");
            ringGo.transform.SetParent(card.transform, false);
            var ringRt = ringGo.AddComponent<RectTransform>();
            ringRt.anchorMin = new Vector2(0.5f, 1f);
            ringRt.anchorMax = new Vector2(0.5f, 1f);
            ringRt.pivot = new Vector2(0.5f, 1f);
            ringRt.anchoredPosition = new Vector2(0, -286);
            ringRt.sizeDelta = new Vector2(210, 210);
            var ringImg = ringGo.AddComponent<Image>();
            ringImg.sprite = MergeSprites.Circle;
            ringImg.color = MergEraStyle.Lerp(MergEraStyle.Primary, Color.black, 0.5f).With(0.6f);
            ringImg.raycastTarget = false;

            nodeIcon = MakeCircleImage(card.transform, "NodeColor",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -297), new Vector2(188, 188), MergEraStyle.Primary);

            var innerGo = new GameObject("Inner");
            innerGo.transform.SetParent(card.transform, false);
            var innerRt = innerGo.AddComponent<RectTransform>();
            innerRt.anchorMin = new Vector2(0.5f, 1f);
            innerRt.anchorMax = new Vector2(0.5f, 1f);
            innerRt.pivot = new Vector2(0.5f, 1f);
            innerRt.anchoredPosition = new Vector2(0, -306);
            innerRt.sizeDelta = new Vector2(152, 152);
            var innerImg = innerGo.AddComponent<Image>();
            innerImg.sprite = MergeSprites.Circle;
            innerImg.color = Color.white.With(0.94f);
            innerImg.raycastTarget = false;

            nodeNumberText = MakeText(card.transform, "NodeNumber", "1",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -326), TextAnchor.UpperCenter, 80, new Vector2(190, 112));
            nodeNumberText.color = MergEraStyle.Lerp(MergEraStyle.Primary, Color.black, 0.35f);
            nodeNumberText.fontStyle = FontStyle.Bold;

            // Stars row underneath the node.
            starsText = MakeText(card.transform, "Stars", MergEraLocale.Get("level_preview.no_stars"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -510), TextAnchor.UpperCenter, 38, new Vector2(500, 48));
            starsText.color = MergEraStyle.TextMuted;
            starsText.fontStyle = FontStyle.Bold;

            // Info rows: goal, moves, reward.
            BuildInfoRow(card.transform, "GoalRow", -600, "GOAL", out goalText, MergEraStyle.Primary);
            BuildInfoRow(card.transform, "MovesRow", -682, "MOVES", out movesText, MergEraStyle.Warning);
            BuildInfoRow(card.transform, "RewardRow", -764, "REWARD", out rewardText, MergEraStyle.Gold);

            // Modifier badges row, sitting just above the PLAY button.
            var modRow = new GameObject("ModifierRow");
            modRow.transform.SetParent(card.transform, false);
            var modRt = modRow.AddComponent<RectTransform>();
            modRt.anchorMin = new Vector2(0.5f, 0f);
            modRt.anchorMax = new Vector2(0.5f, 0f);
            modRt.pivot = new Vector2(0.5f, 0f);
            modRt.anchoredPosition = new Vector2(0, 585);
            modRt.sizeDelta = new Vector2(760, 56);
            var modLayout = modRow.AddComponent<HorizontalLayoutGroup>();
            modLayout.childAlignment = TextAnchor.MiddleCenter;
            modLayout.spacing = 12f;
            modLayout.childForceExpandWidth = false;
            modLayout.childForceExpandHeight = false;
            modLayout.childControlWidth = false;
            modLayout.childControlHeight = false;
            modifierRow = modRow.transform;

            var boostPanel = new GameObject("BoosterPanel");
            boostPanel.transform.SetParent(card.transform, false);
            var boostPanelRt = boostPanel.AddComponent<RectTransform>();
            boostPanelRt.anchorMin = new Vector2(0.5f, 0f);
            boostPanelRt.anchorMax = new Vector2(0.5f, 0f);
            boostPanelRt.pivot = new Vector2(0.5f, 0f);
            boostPanelRt.anchoredPosition = new Vector2(0, 205);
            boostPanelRt.sizeDelta = new Vector2(820, 330);
            var boostPanelBg = MergEraStyle.SetRoundedBg(boostPanel, MergEraStyle.CornerButton, MergEraStyle.BgBand.With(0.78f));
            boostPanelBg.raycastTarget = false;

            var boostHeader = MakeText(boostPanel.transform, "BoosterHeader", MergEraLocale.Get("level_preview.boosters").ToUpperInvariant(),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -18), TextAnchor.UpperCenter, 26, new Vector2(700, 34));
            boostHeader.color = MergEraStyle.TextPrimary;
            boostHeader.fontStyle = FontStyle.Bold;

            var boostAccent = new GameObject("BoosterAccent");
            boostAccent.transform.SetParent(boostPanel.transform, false);
            var boostAccentRt = boostAccent.AddComponent<RectTransform>();
            boostAccentRt.anchorMin = new Vector2(0.5f, 1f);
            boostAccentRt.anchorMax = new Vector2(0.5f, 1f);
            boostAccentRt.pivot = new Vector2(0.5f, 1f);
            boostAccentRt.anchoredPosition = new Vector2(0, -58);
            boostAccentRt.sizeDelta = new Vector2(520, 5);
            var boostAccentImg = MergEraStyle.SetRoundedBg(boostAccent, MergEraStyle.CornerSmall, MergEraStyle.Gold.With(0.9f));
            boostAccentImg.raycastTarget = false;

            var boostRow = new GameObject("BoosterRow");
            boostRow.transform.SetParent(boostPanel.transform, false);
            var bRt = boostRow.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 0f);
            bRt.anchorMax = new Vector2(0.5f, 0f);
            bRt.pivot = new Vector2(0.5f, 0f);
            bRt.anchoredPosition = new Vector2(0, 24);
            bRt.sizeDelta = new Vector2(792, 230);
            var bLayout = boostRow.AddComponent<HorizontalLayoutGroup>();
            bLayout.childAlignment = TextAnchor.MiddleCenter;
            bLayout.spacing = 18f;
            bLayout.childForceExpandWidth = false;
            bLayout.childForceExpandHeight = false;
            bLayout.childControlWidth = false;
            bLayout.childControlHeight = false;
            boosterRow = boostRow.transform;

            // Only pre-level boosters belong in the preview. In-game boosters live on the HUD.
            foreach (var b in Boosters.All)
            {
                if (Boosters.IsIngame(b.id)) continue;
                BuildBoosterChip(b);
            }

            // Primary PLAY button.
            playButton = MakeButton(card.transform, "PlayButton", MergEraLocale.Get("level_preview.play"),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 52), new Vector2(740, 142), 58,
                MergEraStyle.Success, OnPlayClicked);
            playLabel = playButton.GetComponentInChildren<Text>();
            playButton.gameObject.AddComponent<UIPulse>(); // gentle attention pulse
        }

        void BuildInfoRow(Transform parent, string name, float y, string label, out Text valueText, Color accent)
        {
            var row = new GameObject(name);
            row.transform.SetParent(parent, false);
            var rowRt = row.AddComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0.5f, 1f);
            rowRt.anchorMax = new Vector2(0.5f, 1f);
            rowRt.pivot = new Vector2(0.5f, 1f);
            rowRt.anchoredPosition = new Vector2(0, y);
            rowRt.sizeDelta = new Vector2(720, 78);
            var rowBg = MergEraStyle.SetRoundedBg(row, MergEraStyle.CornerPill, MergEraStyle.BgElevated.With(0.85f));
            rowBg.raycastTarget = false;

            var labelText = MakeText(row.transform, "Label", label,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(28, 0), TextAnchor.MiddleLeft, 22, new Vector2(180, 50));
            labelText.color = accent;
            labelText.fontStyle = FontStyle.Bold;

            valueText = MakeText(row.transform, "Value", "—",
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-28, 0), TextAnchor.MiddleRight, 28, new Vector2(480, 50));
            valueText.color = MergEraStyle.TextPrimary;
            valueText.fontStyle = FontStyle.Bold;
        }

        Image MakeCircleImage(Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = MergeSprites.Circle;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        Text MakeText(Transform parent, string name, string content,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, TextAnchor align, int size, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            var t = go.AddComponent<Text>();
            t.text = content;
            t.font = font;
            t.fontSize = size;
            t.color = Color.white;
            t.alignment = align;
            MergEraStyle.FitText(t, Mathf.Max(14, size - 16));
            t.raycastTarget = false;
            return t;
        }

        Button MakeButton(Transform parent, string name, string label,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, Vector2 sizeDelta, int fontSize, Color bgColor,
            UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            var bg = MergEraStyle.SetRoundedBg(go, MergEraStyle.CornerButton, bgColor);
            MergEraStyle.AddShadow(bg, 0.22f, -4f);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(onClick);
            MergEraStyle.StyleButton(btn, bgColor);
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
            t.fontSize = fontSize;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = MergEraStyle.ButtonText(bgColor);
            t.fontStyle = FontStyle.Bold;
            MergEraStyle.FitText(t, Mathf.Max(16, fontSize - 18));
            t.raycastTarget = false;
            return btn;
        }
    }
}
