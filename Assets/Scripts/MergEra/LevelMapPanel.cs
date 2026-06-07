using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MergEra
{
    /// Candy-Crush style level map: vertical scrollable winding path of circular level nodes
    /// connected by dotted lines. Unlocked levels are colored, locked levels are greyed out,
    /// completed levels show 1-3 stars above their node.
    public class LevelMapPanel : MonoBehaviour
    {
        public MergeGameManager game;
        public PlayerProfile profile;
        public LevelPreviewPanel previewPanel;
        [Tooltip("Optional: used to show merge-object art as map landmarks and node badges.")]
        public MergeChain chain;
        public bool showOnStart = true;

        [Header("Layout")]
        [Tooltip("Vertical distance between consecutive level nodes inside the scroll content.")]
        public float nodeSpacing = 260f;
        [Tooltip("Horizontal swing amplitude of the winding path (S-curve from -amp to +amp).")]
        public float swingAmplitude = 200f;
        [Tooltip("How many levels for one full S-curve cycle.")]
        public float cyclePeriod = 4f;
        [Tooltip("Node diameter in pixels (reference resolution).")]
        public float nodeSize = 150f;
        [Tooltip("Distance from node center to first star.")]
        public float starOffsetY = 105f;
        const float ContentTopPad = 370f;

        [Header("Background")]
        [Tooltip("If set, this sprite replaces the procedural gradient (drop in a 1080×1920 PNG).")]
        public Sprite customBackgroundSprite;
        [Tooltip("Loads polished level-map sprites from Resources/MergEra/LevelMap.")]
        public bool useLevelMapArt = true;
        public string levelMapArtResourceRoot = "MergEra/LevelMap";
        [Tooltip("How many levels each era covers — used to position the gradient bands and era banners.")]
        public int levelsPerEra = 20;

        // Dragon-creature palette — top of the map (hatchery) to bottom (elder citadel).
        static readonly Color[] EraTints =
        {
            new Color(0.76f, 0.30f, 0.16f, 1f),   // Dragon Hatchery — ember / volcanic rock
            new Color(0.42f, 0.55f, 0.33f, 1f),   // Wyvern Ruins — moss / ancient stone
            new Color(0.42f, 0.72f, 0.86f, 1f),   // Frost Beast Peaks — ice blue
            new Color(0.24f, 0.48f, 0.31f, 1f),   // Hydra Swamp — toxic green
            new Color(0.50f, 0.34f, 0.77f, 1f),   // Elder Dragon Citadel — arcane violet
        };

        static readonly string[] EraDisplayNames =
        {
            "DRAGON HATCHERY",
            "WYVERN RUINS",
            "FROST BEAST PEAKS",
            "HYDRA SWAMP",
            "ELDER DRAGON CITADEL",
        };

        static readonly string[] EraBandSpriteNames =
        {
            "LevelMap_EraBand_01_Prehistory",
            "LevelMap_EraBand_02_Antiquity",
            "LevelMap_EraBand_03_MiddleAges",
            "LevelMap_EraBand_04_Industrial",
            "LevelMap_EraBand_05_Modernity",
        };

        static readonly int[,] EraPropTiers =
        {
            { 3, 5, 7 },
            { 9, 12, 15 },
            { 17, 20, 22 },
            { 24, 26, 28 },
            { 30, 32, 33 },
        };

        Canvas canvas;
        GameObject root;
        Font font;
        ScrollRect scrollRect;
        RectTransform scrollContent;
        Text progressText;
        readonly Dictionary<string, Sprite> levelMapArtCache = new Dictionary<string, Sprite>();

        bool isOpen;
        float resumeTimeScale = 1f;

        void Start()
        {
            if (game == null) game = FindAnyObjectByType<MergeGameManager>();
            if (profile == null) profile = PlayerProfile.Instance != null ? PlayerProfile.Instance : FindAnyObjectByType<PlayerProfile>();
            ResolveMergeChain();

            BuildCanvas();
            BuildLayout();
            Hide();

            if (showOnStart && (profile == null || profile.data.tutorialShown))
                Show();
        }

        public void Show()
        {
            if (!isOpen)
            {
                resumeTimeScale = Time.timeScale == 0f ? 1f : Time.timeScale;
                Time.timeScale = 0f;
                isOpen = true;
            }
            if (root != null) root.SetActive(true);
            Refresh();
            // Scroll to the player's current focus (last unlocked level).
            ScrollToCurrent();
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
            if (scrollContent == null) return;
            ResolveMergeChain();

            for (int i = scrollContent.childCount - 1; i >= 0; i--)
            {
                var child = scrollContent.GetChild(i);
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }

            int count = MergEraLevelCatalog.MaxLevel;
            if (progressText != null) progressText.text = MergEraLocale.Format("map.progress_format", UnlockedLevelCount(count), count);
            if (count <= 0)
            {
                var empty = MakeText(scrollContent, "NoLevelsText", MergEraLocale.Get("map.no_levels"),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, TextAnchor.MiddleCenter, 42, new Vector2(700f, 90f), MergEraStyle.Danger);
                empty.fontStyle = FontStyle.Bold;
                scrollContent.sizeDelta = new Vector2(scrollContent.sizeDelta.x, 600f);
                return;
            }

            // Era zone watermarks behind everything else.
            BuildEraZones(scrollContent);

            // First pass: connectors (drawn behind nodes).
            for (int level = 1; level < count; level++)
            {
                Vector2 a = NodePosition(level);
                Vector2 b = NodePosition(level + 1);
                int aStars = profile != null ? profile.GetChallengeStars(level) : 0;
                BuildConnector(scrollContent, a, b, aStars > 0);
            }

            // Second pass: nodes (on top of connectors).
            for (int level = 1; level <= count; level++)
                BuildLevelNode(scrollContent, MergEraLevelCatalog.Get(level));

            // Size the content so the scroll has room for every level + top/bottom padding.
            float topPad = ContentTopPad; // room above the first node and the era title ribbon
            float bottomPad = 260f;  // room below the last node for the final star row
            float contentHeight = topPad + count * nodeSpacing + bottomPad;
            scrollContent.sizeDelta = new Vector2(scrollContent.sizeDelta.x, contentHeight);
        }

        /// Vertical position (within the scroll content, pivot at top) for level N.
        /// The first node sits at -topPad and each subsequent node is `nodeSpacing` lower.
        /// X swings as a sine wave for the winding path.
        Vector2 NodePosition(int level)
        {
            float y = -ContentTopPad - (level - 1) * nodeSpacing;
            float x = Mathf.Sin((level - 1) * Mathf.PI * 2f / Mathf.Max(1f, cyclePeriod)) * swingAmplitude;
            return new Vector2(x, y);
        }

        void ScrollToCurrent()
        {
            if (scrollRect == null || scrollContent == null) return;
            int focusLevel = 1;
            if (profile != null)
            {
                for (int l = 1; l <= MergEraLevelCatalog.MaxLevel; l++)
                {
                    if (profile.IsChallengeUnlocked(l)) focusLevel = l;
                    else break;
                }
            }

            float contentH = scrollContent.sizeDelta.y;
            float viewportH = ((RectTransform)scrollRect.viewport.transform).rect.height;
            if (contentH <= viewportH) { scrollRect.verticalNormalizedPosition = 1f; return; }
            // NodePosition returns negative y from the content top. Convert to normalized scroll.
            float nodeY = -NodePosition(focusLevel).y; // positive depth from top
            float normalized = 1f - Mathf.Clamp01((nodeY - viewportH * 0.45f) / (contentH - viewportH));
            scrollRect.verticalNormalizedPosition = normalized;
        }

        int UnlockedLevelCount(int total)
        {
            if (profile == null) return Mathf.Max(0, total);
            int unlocked = 0;
            for (int l = 1; l <= total; l++)
            {
                if (!profile.IsChallengeUnlocked(l)) break;
                unlocked++;
            }
            return unlocked;
        }

        void ResolveMergeChain()
        {
            if (chain != null) return;
            if (game != null && game.chain != null)
            {
                chain = game.chain;
                return;
            }

            var spawner = game != null && game.spawner != null
                ? game.spawner
                : FindAnyObjectByType<MergeSpawner>();
            if (spawner != null && spawner.chain != null)
            {
                chain = spawner.chain;
                return;
            }

#if UNITY_EDITOR
            string[] guids = UnityEditor.AssetDatabase.FindAssets("t:MergeChain");
            if (guids != null && guids.Length > 0)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
                chain = UnityEditor.AssetDatabase.LoadAssetAtPath<MergeChain>(path);
            }
#endif
        }

        // ===== Canvas / layout =====

        void BuildCanvas()
        {
            var canvasGO = new GameObject("LevelMapCanvas");
            canvasGO.transform.SetParent(transform, false);
            canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1300;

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
            const float headerHeight = 232f;

            root = new GameObject("Root");
            root.transform.SetParent(canvas.transform, false);
            var rootRt = root.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            root.AddComponent<MergEraSafeArea>();

            BuildMapBackground(root.transform);

            // === Scroll view (the winding path) ===
            var scrollGo = new GameObject("ScrollView");
            scrollGo.transform.SetParent(root.transform, false);
            var scrollRt = scrollGo.AddComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0f, 0f);
            scrollRt.anchorMax = new Vector2(1f, 1f);
            scrollRt.pivot = new Vector2(0.5f, 0.5f);
            // Leave room for the header (top) and the back button area.
            scrollRt.offsetMin = new Vector2(0f, 0f);
            scrollRt.offsetMax = new Vector2(0f, -headerHeight);

            // The scroll view needs a transparent Image just so it captures raycasts for dragging.
            var scrollImg = scrollGo.AddComponent<Image>();
            scrollImg.color = new Color(0f, 0f, 0f, 0f);
            scrollImg.raycastTarget = true;

            scrollRect = scrollGo.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = 30f;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.elasticity = 0.1f;
            scrollRect.inertia = true;
            scrollRect.decelerationRate = 0.135f;

            var viewportGo = new GameObject("Viewport");
            viewportGo.transform.SetParent(scrollGo.transform, false);
            var viewportRt = viewportGo.AddComponent<RectTransform>();
            viewportRt.anchorMin = Vector2.zero;
            viewportRt.anchorMax = Vector2.one;
            viewportRt.pivot = new Vector2(0.5f, 0.5f);
            viewportRt.offsetMin = Vector2.zero;
            viewportRt.offsetMax = Vector2.zero;
            // RectMask2D clips children to the viewport's RectTransform bounds. No sprite or
            // Graphic needed (unlike the older `Mask` component, which silently culls everything
            // when its Image has no sprite — that was the empty-screen bug).
            viewportGo.AddComponent<RectMask2D>();

            var contentGo = new GameObject("Content");
            contentGo.transform.SetParent(viewportGo.transform, false);
            scrollContent = contentGo.AddComponent<RectTransform>();
            scrollContent.anchorMin = new Vector2(0f, 1f);
            scrollContent.anchorMax = new Vector2(1f, 1f);
            scrollContent.pivot = new Vector2(0.5f, 1f);
            scrollContent.anchoredPosition = Vector2.zero;
            scrollContent.sizeDelta = new Vector2(0f, 2000f);

            scrollRect.viewport = viewportRt;
            scrollRect.content = scrollContent;

            // === Header (above the scroll view) ===
            var header = new GameObject("Header");
            header.transform.SetParent(root.transform, false);
            var headerRt = header.AddComponent<RectTransform>();
            headerRt.anchorMin = new Vector2(0f, 1f);
            headerRt.anchorMax = new Vector2(1f, 1f);
            headerRt.pivot = new Vector2(0.5f, 1f);
            headerRt.anchoredPosition = Vector2.zero;
            headerRt.sizeDelta = new Vector2(0f, headerHeight);
            var headerImg = MergEraStyle.SetRoundedBg(header, 1, MergEraStyle.BgSurface.With(0.96f));
            headerImg.raycastTarget = false;
            MergEraStyle.AddShadow(headerImg, 0.18f, -5f);

            var title = MakeText(root.transform, "Title", MergEraLocale.Get("map.title"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -58f), TextAnchor.UpperCenter, 54, new Vector2(560f, 72f), MergEraStyle.TextPrimary);
            title.fontStyle = FontStyle.Bold;
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 42;
            title.resizeTextMaxSize = 54;
            MergEraStyle.AddShadow(title, 0.34f);

            var subtitle = MakeText(root.transform, "Subtitle", MergEraLocale.Get("map.subtitle"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -122f), TextAnchor.UpperCenter, 26, new Vector2(560f, 38f), MergEraStyle.TextSecondary);
            subtitle.resizeTextForBestFit = true;
            subtitle.resizeTextMinSize = 18;
            subtitle.resizeTextMaxSize = 26;

            MakeButton(root.transform, "CloseButton", "<",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40f, -54f), new Vector2(92f, 78f), 44,
                MergEraStyle.BgElevated, Hide);

            BuildProgressChip(root.transform);
        }

        /// Static map background. If a custom sprite is provided, it stretches across the
        /// whole map. Otherwise, a soft procedural texture blends the eras vertically.
        void BuildMapBackground(Transform parent)
        {
            Sprite artSprite = customBackgroundSprite != null
                ? customBackgroundSprite
                : LevelMapArt("LevelMap_Background_Base");

            var bg = new GameObject(artSprite != null ? "MapBackgroundImage" : "MapBackgroundTexture");
            bg.transform.SetParent(parent, false);
            var bgRt = bg.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            var img = bg.AddComponent<Image>();
            img.sprite = artSprite != null ? artSprite : MergeSprites.LevelMapBackground(EraTints);
            img.color = Color.white;
            img.preserveAspect = false;
            img.raycastTarget = false;
        }

        Sprite LevelMapArt(string assetName)
        {
            if (!useLevelMapArt || string.IsNullOrEmpty(assetName)) return null;
            if (levelMapArtCache.TryGetValue(assetName, out Sprite cached)) return cached;

            string rootPath = string.IsNullOrEmpty(levelMapArtResourceRoot)
                ? "MergEra/LevelMap"
                : levelMapArtResourceRoot.TrimEnd('/');
            string path = $"{rootPath}/{assetName}";
            Sprite sprite = Resources.Load<Sprite>(path);
            if (sprite == null)
            {
                Sprite[] all = Resources.LoadAll<Sprite>(path);
                if (all != null && all.Length > 0) sprite = all[0];
            }

            levelMapArtCache[assetName] = sprite;
            return sprite;
        }

        Sprite EraBandArt(int era)
        {
            if (EraBandSpriteNames == null || EraBandSpriteNames.Length == 0) return null;
            int index = Mathf.Clamp(era, 0, EraBandSpriteNames.Length - 1);
            return LevelMapArt(EraBandSpriteNames[index]);
        }

        Sprite LevelNodeArt(bool unlocked, int stars, bool isCurrent)
        {
            if (!unlocked) return LevelMapArt("LevelMap_Node_Locked");
            if (isCurrent) return LevelMapArt("LevelMap_Node_Current");
            if (stars > 0) return LevelMapArt("LevelMap_Node_Completed");
            return LevelMapArt("LevelMap_Node_Unplayed");
        }

        /// Era banners and decorative merge objects drawn behind the level nodes. They give
        /// the long road visual landmarks without covering the map in opaque bands.
        void BuildEraZones(Transform scrollParent)
        {
            int eraCount = EraTints.Length;
            for (int era = 0; era < eraCount; era++)
            {
                int firstLevel = era * levelsPerEra + 1;
                int lastLevel = Mathf.Min((era + 1) * levelsPerEra, MergEraLevelCatalog.MaxLevel);
                if (firstLevel > MergEraLevelCatalog.MaxLevel) break;

                Vector2 firstPos = NodePosition(firstLevel);
                Vector2 lastPos = NodePosition(lastLevel);
                // Ribbon sits halfway between the previous era's last node and this era's
                // first node for eras 1+. For era 0 there is no previous node above it, so
                // the ribbon is pushed higher to clear the first level's star row (which
                // sits at firstPos.y + 126 and otherwise touches the ribbon bottom).
                float ribbonCenterY = (era == 0)
                    ? firstPos.y + 200f
                    : firstPos.y + nodeSpacing * 0.5f;
                float top = Mathf.Max(firstPos.y + nodeSpacing * 0.5f, ribbonCenterY + 90f);
                float bottom = lastPos.y - nodeSpacing * 0.35f;
                float middle = (top + bottom) * 0.5f;

                BuildEraArtBand(scrollParent, era, new Vector2(0f, middle), Mathf.Abs(bottom - top));
                // Line is drawn FIRST so the ribbon stacks above it (z-order). Position is
                // slightly below the ribbon so it reads as "under the title", not crossing
                // through it. Tight gap because nodeSpacing only leaves ~23px between ribbon
                // bottom and the first node top.
                BuildEraBoundaryLine(scrollParent, era, new Vector2(0f, ribbonCenterY - 44f));
                BuildEraRibbon(scrollParent, era, new Vector2(0f, ribbonCenterY));

                for (int i = 0; i < 3; i++)
                {
                    int refLevel = Mathf.Clamp(firstLevel + 4 + i * 5, firstLevel, lastLevel);
                    Vector2 refPos = NodePosition(refLevel);
                    float side = refPos.x >= 0f ? -1f : 1f;
                    float yOffset = i == 1 ? -20f : 28f;
                    float size = i == 1 ? 148f : 118f;
                    int tier = EraPropTier(era, i);
                    BuildMapProp(scrollParent, $"EraProp_{era}_{i}", tier,
                        new Vector2(side * 390f, refPos.y + yOffset), size, EraTints[era].With(0.28f));
                }
            }
        }

        void BuildEraArtBand(Transform parent, int era, Vector2 pos, float availableHeight)
        {
            Sprite sprite = EraBandArt(era);
            if (sprite == null)
            {
                BuildEraSideWash(parent, era, pos, availableHeight);
                return;
            }

            var band = new GameObject($"EraArtBand_{era}");
            band.transform.SetParent(parent, false);
            var rt = band.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(1080f, Mathf.Max(availableHeight + nodeSpacing * 0.9f, 760f));

            var img = band.AddComponent<Image>();
            img.sprite = sprite;
            img.color = Color.white.With(0.94f);
            img.preserveAspect = false;
            img.raycastTarget = false;
        }

        void BuildProgressChip(Transform parent)
        {
            var chip = new GameObject("ProgressChip");
            chip.transform.SetParent(parent, false);
            var rt = chip.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-40f, -54f);
            rt.sizeDelta = new Vector2(188f, 78f);
            var bg = MergEraStyle.SetRoundedBg(chip, MergEraStyle.CornerPill, MergEraStyle.BgElevated.With(0.96f));
            bg.raycastTarget = false;
            MergEraStyle.AddShadow(bg, 0.14f, -3f);

            var icon = new GameObject("StarIcon");
            icon.transform.SetParent(chip.transform, false);
            var iconRt = icon.AddComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(22f, 0f);
            iconRt.sizeDelta = new Vector2(38f, 38f);
            var iconImg = icon.AddComponent<Image>();
            iconImg.sprite = MergeSprites.Star;
            iconImg.color = MergEraStyle.Gold;
            iconImg.raycastTarget = false;

            progressText = MakeText(chip.transform, "ProgressText", "0/0",
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-22f, 0f), TextAnchor.MiddleRight, 30, new Vector2(112f, 50f), MergEraStyle.TextPrimary);
            progressText.fontStyle = FontStyle.Bold;
            progressText.resizeTextForBestFit = true;
            progressText.resizeTextMinSize = 20;
            progressText.resizeTextMaxSize = 30;
        }

        void BuildEraRibbon(Transform parent, int era, Vector2 pos)
        {
            var ribbon = new GameObject($"EraRibbon_{era}");
            ribbon.transform.SetParent(parent, false);
            var rt = ribbon.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(650f, 64f);
            var bg = MergEraStyle.SetRoundedBg(ribbon, MergEraStyle.CornerPill, MergEraStyle.BgElevated.With(0.72f));
            bg.raycastTarget = false;
            MergEraStyle.AddShadow(bg, 0.12f, -2f);

            var accent = new GameObject("Accent");
            accent.transform.SetParent(ribbon.transform, false);
            var accentRt = accent.AddComponent<RectTransform>();
            accentRt.anchorMin = new Vector2(0f, 0f);
            accentRt.anchorMax = new Vector2(0f, 1f);
            accentRt.pivot = new Vector2(0f, 0.5f);
            accentRt.offsetMin = new Vector2(0f, 0f);
            accentRt.offsetMax = new Vector2(20f, 0f);
            var accentImg = MergEraStyle.SetRoundedBg(accent, MergEraStyle.CornerSmall, EraTints[era].With(0.95f));
            accentImg.raycastTarget = false;

            var label = MakeText(ribbon.transform, $"EraLabel_{era}",
                era < EraDisplayNames.Length ? EraDisplayNames[era] : $"ERA {era + 1}",
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(18f, 0f), TextAnchor.MiddleCenter, 34, new Vector2(600f, 54f),
                MergEraStyle.Lerp(EraTints[era], Color.black, 0.55f));
            label.fontStyle = FontStyle.Bold;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 24;
            label.resizeTextMaxSize = 34;
        }

        void BuildEraBoundaryLine(Transform parent, int era, Vector2 pos)
        {
            var line = new GameObject($"EraLine_{era}");
            line.transform.SetParent(parent, false);
            var rt = line.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            // Slim line so it slots neatly under the ribbon without colliding with the next
            // node. The sliced divider sprite contains end-cap decorations that read fine at
            // ~10px tall; the fallback is a flat colored bar.
            rt.sizeDelta = new Vector2(760f, 10f);

            Sprite divider = LevelMapArt("LevelMap_EraDivider");
            Image img;
            if (divider != null)
            {
                img = line.AddComponent<Image>();
                img.sprite = divider;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f;
                img.color = EraTints[era].With(0.74f);
            }
            else
            {
                rt.sizeDelta = new Vector2(760f, 5f);
                img = MergEraStyle.SetRoundedBg(line, 3, EraTints[era].With(0.36f));
            }
            img.raycastTarget = false;
        }

        void BuildEraSideWash(Transform parent, int era, Vector2 pos, float availableHeight)
        {
            var wash = new GameObject($"EraWash_{era}");
            wash.transform.SetParent(parent, false);
            var rt = wash.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos + new Vector2(era % 2 == 0 ? -390f : 390f, 0f);
            rt.sizeDelta = new Vector2(420f, Mathf.Min(availableHeight * 0.58f, 980f));
            var img = MergEraStyle.SetRoundedBg(wash, MergEraStyle.CornerCard, EraTints[era].With(0.13f));
            img.raycastTarget = false;
        }

        int EraPropTier(int era, int slot)
        {
            int safeEra = Mathf.Clamp(era, 0, EraPropTiers.GetLength(0) - 1);
            int safeSlot = Mathf.Clamp(slot, 0, EraPropTiers.GetLength(1) - 1);
            return EraPropTiers[safeEra, safeSlot];
        }

        void BuildMapProp(Transform parent, string name, int tier, Vector2 pos, float size, Color backColor)
        {
            ResolveMergeChain();
            if (chain == null || chain.MaxLevel <= 0) return;

            var data = chain.Get(Mathf.Clamp(tier, 1, chain.MaxLevel));
            if (data == null || data.sprite == null) return;

            var plate = new GameObject($"{name}_Plate");
            plate.transform.SetParent(parent, false);
            var plateRt = plate.AddComponent<RectTransform>();
            plateRt.anchorMin = new Vector2(0.5f, 1f);
            plateRt.anchorMax = new Vector2(0.5f, 1f);
            plateRt.pivot = new Vector2(0.5f, 0.5f);
            plateRt.anchoredPosition = pos;
            plateRt.sizeDelta = new Vector2(size + 34f, size + 34f);
            var plateImg = plate.AddComponent<Image>();
            plateImg.sprite = MergeSprites.Circle;
            plateImg.color = backColor;
            plateImg.raycastTarget = false;

            var icon = new GameObject(name);
            icon.transform.SetParent(parent, false);
            var iconRt = icon.AddComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 1f);
            iconRt.anchorMax = new Vector2(0.5f, 1f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.anchoredPosition = pos + new Vector2(0f, 4f);
            iconRt.sizeDelta = new Vector2(size, size);
            var img = icon.AddComponent<Image>();
            img.sprite = data.sprite;
            img.color = Color.white.With(0.86f);
            img.preserveAspect = true;
            img.raycastTarget = false;
            MergEraStyle.AddShadow(img, 0.14f, -4f);
        }

        void BuildPathSegment(Transform parent, Vector2 from, Vector2 to, float thickness, Color color, string name)
        {
            Vector2 delta = to - from;
            float length = delta.magnitude;
            if (length <= 0.1f) return;

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = (from + to) * 0.5f;
            rt.sizeDelta = new Vector2(length, thickness);
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);

            Sprite segmentSprite = LevelMapArt("LevelMap_PathSegment");
            Image img;
            if (segmentSprite != null)
            {
                img = go.AddComponent<Image>();
                img.sprite = segmentSprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f;
                img.color = color;
            }
            else
            {
                img = MergEraStyle.SetRoundedBg(go, Mathf.RoundToInt(thickness * 0.5f), color);
            }
            img.raycastTarget = false;
        }

        void BuildGoalBadge(Transform parent, MergEraLevelDefinition level)
        {
            if (level == null || !level.HasTileGoal) return;
            ResolveMergeChain();
            if (chain == null || chain.MaxLevel <= 0) return;

            var data = chain.Get(Mathf.Clamp(level.targetTileLevel, 1, chain.MaxLevel));
            if (data == null || data.sprite == null) return;

            var badge = new GameObject("GoalBadge");
            badge.transform.SetParent(parent, false);
            var badgeRt = badge.AddComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0.5f, 0.5f);
            badgeRt.anchorMax = new Vector2(0.5f, 0.5f);
            badgeRt.pivot = new Vector2(0.5f, 0.5f);
            badgeRt.anchoredPosition = new Vector2(nodeSize * 0.30f, -nodeSize * 0.30f);
            badgeRt.sizeDelta = new Vector2(58f, 58f);
            var bg = badge.AddComponent<Image>();
            bg.sprite = MergeSprites.Circle;
            bg.color = MergEraStyle.BgElevated.With(0.96f);
            bg.raycastTarget = false;
            MergEraStyle.AddShadow(bg, 0.14f, -2f);

            var icon = new GameObject("Icon");
            icon.transform.SetParent(badge.transform, false);
            var iconRt = icon.AddComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.anchoredPosition = Vector2.zero;
            iconRt.sizeDelta = new Vector2(44f, 44f);
            var img = icon.AddComponent<Image>();
            img.sprite = data.sprite;
            img.color = Color.white;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        void BuildLockIcon(Transform parent, float parentSize)
        {
            var lockGo = new GameObject("LockIcon");
            lockGo.transform.SetParent(parent, false);
            var rt = lockGo.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(parentSize * 0.42f, parentSize * 0.42f);
            var img = lockGo.AddComponent<Image>();
            Sprite lockSprite = LevelMapArt("LevelMap_Lock");
            img.sprite = lockSprite != null ? lockSprite : MergeSprites.Lock;
            img.color = lockSprite != null ? Color.white : MergEraStyle.TextMuted.With(0.82f);
            img.raycastTarget = false;
        }

        // ===== Path nodes + connectors =====

        void BuildConnector(Transform parent, Vector2 from, Vector2 to, bool fromCompleted)
        {
            BuildPathSegment(parent, from, to, 22f, MergEraStyle.TextPrimary.With(0.08f), "PathShadow");
            BuildPathSegment(parent, from, to, 10f,
                fromCompleted ? MergEraStyle.Gold.With(0.48f) : MergEraStyle.TextMuted.With(0.22f),
                "PathFill");

            // Draw small beads along the line between two nodes (Candy-Crush style).
            const int dotCount = 5;
            const float dotSize = 16f;
            Color color = fromCompleted ? MergEraStyle.Gold.With(0.92f) : MergEraStyle.BgElevated.With(0.62f);
            for (int i = 1; i <= dotCount; i++)
            {
                float t = i / (float)(dotCount + 1);
                Vector2 pos = Vector2.Lerp(from, to, t);

                var dot = new GameObject($"Dot_{i}");
                dot.transform.SetParent(parent, false);
                var rt = dot.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = pos;
                rt.sizeDelta = new Vector2(dotSize, dotSize);
                var img = dot.AddComponent<Image>();
                Sprite dotSprite = LevelMapArt("LevelMap_PathDot");
                img.sprite = dotSprite != null ? dotSprite : MergeSprites.Circle;
                img.color = color;
                img.raycastTarget = false;
                MergEraStyle.AddShadow(img, 0.18f, -1.5f);
            }
        }

        void BuildLevelNode(Transform parent, MergEraLevelDefinition level)
        {
            Vector2 pos = NodePosition(level.levelNumber);
            bool unlocked = profile == null || profile.IsChallengeUnlocked(level.levelNumber);
            int stars = profile != null ? profile.GetChallengeStars(level.levelNumber) : 0;

            // The "current" level is the deepest unlocked but unbeaten level — this is the
            // one the player should tap next, so we pulse it like Candy Crush does.
            bool isCurrent = unlocked && stars == 0 && IsFirstZeroStarUnlocked(level.levelNumber);

            // Colour the node by progress: locked = grey, unplayed = blue, started = gold, perfect = green.
            Color nodeColor;
            if (!unlocked) nodeColor = MergEraStyle.Lerp(MergEraStyle.TextMuted, MergEraStyle.BgElevated, 0.25f).With(0.82f);
            else if (stars >= 3) nodeColor = MergEraStyle.Success;
            else if (stars >= 1) nodeColor = MergEraStyle.Gold;
            else nodeColor = MergEraStyle.Primary;

            Sprite nodeSprite = LevelNodeArt(unlocked, stars, isCurrent);
            bool hasNodeArt = nodeSprite != null;

            if (isCurrent)
            {
                var halo = new GameObject($"CurrentHalo_{level.levelNumber}");
                halo.transform.SetParent(parent, false);
                var haloRt = halo.AddComponent<RectTransform>();
                haloRt.anchorMin = new Vector2(0.5f, 1f);
                haloRt.anchorMax = new Vector2(0.5f, 1f);
                haloRt.pivot = new Vector2(0.5f, 0.5f);
                haloRt.anchoredPosition = pos;
                haloRt.sizeDelta = new Vector2(nodeSize + 58f, nodeSize + 58f);
                var haloImg = halo.AddComponent<Image>();
                Sprite haloSprite = LevelMapArt("LevelMap_Node_Halo");
                haloImg.sprite = haloSprite != null ? haloSprite : MergeSprites.Circle;
                haloImg.color = haloSprite != null ? Color.white : MergEraStyle.Primary.With(0.20f);
                haloImg.raycastTarget = false;
                var haloPulse = halo.AddComponent<UIPulse>();
                haloPulse.minScale = 0.98f;
                haloPulse.maxScale = 1.08f;
                haloPulse.period = 1.25f;
            }

            if (!hasNodeArt)
            {
                // Drop shadow and outer ring.
                var shadow = new GameObject($"NodeShadow_{level.levelNumber}");
                shadow.transform.SetParent(parent, false);
                var shadowRt = shadow.AddComponent<RectTransform>();
                shadowRt.anchorMin = new Vector2(0.5f, 1f);
                shadowRt.anchorMax = new Vector2(0.5f, 1f);
                shadowRt.pivot = new Vector2(0.5f, 0.5f);
                shadowRt.anchoredPosition = pos + new Vector2(0f, -10f);
                shadowRt.sizeDelta = new Vector2(nodeSize + 30f, nodeSize + 30f);
                var shadowImg = shadow.AddComponent<Image>();
                shadowImg.sprite = MergeSprites.Circle;
                shadowImg.color = new Color(0.17f, 0.09f, 0.04f, unlocked ? 0.26f : 0.14f);
                shadowImg.raycastTarget = false;

                var ring = new GameObject($"Ring_{level.levelNumber}");
                ring.transform.SetParent(parent, false);
                var ringRt = ring.AddComponent<RectTransform>();
                ringRt.anchorMin = new Vector2(0.5f, 1f);
                ringRt.anchorMax = new Vector2(0.5f, 1f);
                ringRt.pivot = new Vector2(0.5f, 0.5f);
                ringRt.anchoredPosition = pos;
                ringRt.sizeDelta = new Vector2(nodeSize + 28f, nodeSize + 28f);
                var ringImg = ring.AddComponent<Image>();
                ringImg.sprite = MergeSprites.Circle;
                ringImg.color = unlocked
                    ? MergEraStyle.Lerp(nodeColor, Color.black, 0.42f).With(0.78f)
                    : MergEraStyle.TextMuted.With(0.38f);
                ringImg.raycastTarget = false;
            }

            // The clickable node itself.
            var node = new GameObject($"Level_{level.levelNumber}");
            node.transform.SetParent(parent, false);
            var nodeRt = node.AddComponent<RectTransform>();
            nodeRt.anchorMin = new Vector2(0.5f, 1f);
            nodeRt.anchorMax = new Vector2(0.5f, 1f);
            nodeRt.pivot = new Vector2(0.5f, 0.5f);
            nodeRt.anchoredPosition = pos;
            nodeRt.sizeDelta = new Vector2(nodeSize, nodeSize);

            var nodeImg = node.AddComponent<Image>();
            nodeImg.sprite = hasNodeArt ? nodeSprite : MergeSprites.Circle;
            nodeImg.color = hasNodeArt ? Color.white : nodeColor;

            var btn = node.AddComponent<Button>();
            btn.targetGraphic = nodeImg;
            btn.interactable = unlocked;
            int captured = level.levelNumber;
            btn.onClick.AddListener(() => SelectLevel(captured));
            if (hasNodeArt) StyleArtButton(btn);
            else MergEraStyle.StyleButton(btn, nodeColor);
            node.AddComponent<UIButtonPress>();
            if (isCurrent)
            {
                var pulse = node.AddComponent<UIPulse>();
                pulse.minScale = 1.0f;
                pulse.maxScale = 1.10f;
                pulse.period = 1.2f;
            }

            if (!hasNodeArt)
            {
                // White inner disc to make the number pop.
                var innerGo = new GameObject("Inner");
                innerGo.transform.SetParent(node.transform, false);
                var innerRt = innerGo.AddComponent<RectTransform>();
                innerRt.anchorMin = new Vector2(0.5f, 0.5f);
                innerRt.anchorMax = new Vector2(0.5f, 0.5f);
                innerRt.pivot = new Vector2(0.5f, 0.5f);
                innerRt.anchoredPosition = Vector2.zero;
                innerRt.sizeDelta = new Vector2(nodeSize - 30f, nodeSize - 30f);
                var innerImg = innerGo.AddComponent<Image>();
                innerImg.sprite = MergeSprites.Circle;
                innerImg.color = unlocked ? Color.white.With(0.94f) : Color.white.With(0.66f);
                innerImg.raycastTarget = false;
            }

            if (unlocked)
            {
                var numLabel = MakeText(node.transform, "Number", level.levelNumber.ToString(),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, TextAnchor.MiddleCenter, 58,
                    new Vector2(nodeSize, nodeSize),
                    MergEraStyle.Lerp(nodeColor, Color.black, 0.35f));
                numLabel.fontStyle = FontStyle.Bold;
                numLabel.resizeTextForBestFit = true;
                numLabel.resizeTextMinSize = 34;
                numLabel.resizeTextMaxSize = 58;
                BuildGoalBadge(node.transform, level);
            }
            else
            {
                BuildLockIcon(node.transform, nodeSize);
            }

            // Stars row above the node.
            if (unlocked) BuildStarsRow(parent, pos, stars);
        }

        void BuildStarsRow(Transform parent, Vector2 nodeCenter, int stars)
        {
            int total = 3;
            const float starSize = 42f;
            const float starGap = 8f;
            float totalWidth = total * starSize + (total - 1) * starGap;
            Vector2 leftStart = new Vector2(nodeCenter.x - totalWidth * 0.5f + starSize * 0.5f, nodeCenter.y + starOffsetY);

            for (int i = 0; i < total; i++)
            {
                var shadow = new GameObject($"StarShadow_{i}");
                shadow.transform.SetParent(parent, false);
                var shadowRt = shadow.AddComponent<RectTransform>();
                shadowRt.anchorMin = new Vector2(0.5f, 1f);
                shadowRt.anchorMax = new Vector2(0.5f, 1f);
                shadowRt.pivot = new Vector2(0.5f, 0.5f);
                shadowRt.anchoredPosition = new Vector2(leftStart.x + i * (starSize + starGap), leftStart.y - 3f);
                shadowRt.sizeDelta = new Vector2(starSize + 4f, starSize + 4f);
                var shadowImg = shadow.AddComponent<Image>();
                shadowImg.sprite = MergeSprites.Star;
                shadowImg.color = new Color(0.18f, 0.09f, 0.04f, 0.18f);
                shadowImg.raycastTarget = false;

                var star = new GameObject($"Star_{i}");
                star.transform.SetParent(parent, false);
                var rt = star.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(leftStart.x + i * (starSize + starGap), leftStart.y);
                rt.sizeDelta = new Vector2(starSize, starSize);

                var img = star.AddComponent<Image>();
                img.sprite = MergeSprites.Star;
                img.color = (i < stars) ? MergEraStyle.Gold : MergEraStyle.BgElevated.With(0.52f);
                img.raycastTarget = false;
            }
        }

        /// True if this is the lowest-numbered unlocked level the player hasn't earned any
        /// stars on yet — used to pick exactly one node to pulse with attention.
        bool IsFirstZeroStarUnlocked(int levelNumber)
        {
            if (profile == null) return levelNumber == 1;
            for (int l = 1; l < levelNumber; l++)
            {
                if (!profile.IsChallengeUnlocked(l)) return false; // earlier locked → not current
                if (profile.GetChallengeStars(l) == 0) return false; // earlier zero-star → that one wins
            }
            return profile.IsChallengeUnlocked(levelNumber) && profile.GetChallengeStars(levelNumber) == 0;
        }

        void SelectLevel(int levelNumber)
        {
            if (profile != null && !profile.IsChallengeUnlocked(levelNumber)) return;
            // Tapping a node opens the preview popup (the player confirms via PLAY) instead
            // of consuming a life immediately — gives them a chance to see goal + rewards.
            if (previewPanel == null) previewPanel = FindAnyObjectByType<LevelPreviewPanel>();
            if (previewPanel != null)
            {
                previewPanel.Show(levelNumber);
            }
            else if (game != null)
            {
                Hide();
                game.StartChallenge(levelNumber);
            }
        }

        // ===== Generic builders =====

        static void StyleArtButton(Button btn)
        {
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.94f);
            colors.pressedColor = new Color(0.90f, 0.90f, 0.90f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
        }

        Text MakeText(Transform parent, string name, string content,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, TextAnchor align, int size, Vector2 sizeDelta, Color color)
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
            t.color = color;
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
            MergEraStyle.AddShadow(bg, 0.18f, -4f);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(onClick);
            MergEraStyle.StyleButton(btn, bgColor);
            go.AddComponent<UIButtonPress>();

            var text = MakeText(go.transform, "Label", label,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, TextAnchor.MiddleCenter, fontSize, sizeDelta, MergEraStyle.ButtonText(bgColor));
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
            text.fontStyle = FontStyle.Bold;
            MergEraStyle.FitText(text, Mathf.Max(16, fontSize - 18));
            return btn;
        }
    }
}
