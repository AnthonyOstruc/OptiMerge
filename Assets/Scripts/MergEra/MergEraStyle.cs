using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace MergEra
{
    /// Central palette, typography, and runtime helpers used by every UI panel.
    /// Changing a value here re-skins the whole app.
    public static class MergEraStyle
    {
        // ===== Palette: grounded creature-fantasy look =====
        public static readonly Color BgPlayfield = Hex("#121017");
        public static readonly Color BgSurface   = Hex("#F5F0E6");
        public static readonly Color BgElevated  = Hex("#FFFFFF");
        public static readonly Color BgBand      = Hex("#E9DEC9").With(0.94f);
        public static readonly Color BgWall      = Hex("#2B211F");
        public static readonly Color Divider     = Hex("#B68B47");

        public static readonly Color Primary       = Hex("#2BAE9C");
        public static readonly Color PrimaryDark   = Hex("#17645D");
        public static readonly Color Success       = Hex("#4FBF72");
        public static readonly Color SuccessDark   = Hex("#2A7E49");
        public static readonly Color Danger        = Hex("#D94A3A");
        public static readonly Color DangerDark    = Hex("#8E2927");
        public static readonly Color Warning       = Hex("#D58A2A");
        public static readonly Color Accent        = Hex("#8D62E8");
        public static readonly Color Gold          = Hex("#D6A94A");
        public static readonly Color Gem           = Hex("#42C7D8");
        public static readonly Color XpFill        = Hex("#5BB7FF");

        public static readonly Color TextPrimary   = Hex("#2B211A");
        public static readonly Color TextSecondary = Hex("#6D5746");
        public static readonly Color TextMuted     = Hex("#927763");

        static readonly Color[] TileFaces =
        {
            Hex("#E9D7B1"), // early egg shell
            Hex("#D9B073"), // warm nest clay
            Hex("#C56A3B"), // ember scale
            Hex("#7A4633"), // volcanic stone
            Hex("#7D8D58"), // moss scale
            Hex("#5F7E68"), // ruin green
            Hex("#BDE5EF"), // frost shell
            Hex("#6FA9BD"), // ice scale
            Hex("#496C4D"), // swamp hide
            Hex("#2F5C3D"), // hydra green
            Hex("#6B4E90"), // elder violet
            Hex("#D1AF58")  // ancient gold
        };

        static readonly string[] MergeObjectNames =
        {
            "Dragon Egg",
            "Cracked Egg",
            "Hatchling",
            "Ember Hatchling",
            "Young Drake",
            "Cave Imp",
            "Forest Whelp",
            "Horned Whelp",
            "Wyvern Claw",
            "Wyvern",
            "Basilisk",
            "Griffin",
            "Manticore",
            "Chimera",
            "Ancient Wyvern",
            "Frost Egg",
            "Ice Whelp",
            "Frost Drake",
            "Snow Behemoth",
            "Crystal Wyvern",
            "Ice Dragon",
            "Storm Roc",
            "Swamp Scale",
            "Bog Serpent",
            "Hydra Head",
            "Lesser Hydra",
            "Shadow Hydra",
            "Bone Dragon",
            "Elder Scale",
            "Ancient Dragon",
            "Dragon Lord",
            "Celestial Dragon",
            "Eternal Dragon",
        };

        // ===== Geometry =====
        public const int CornerCard    = 42;
        public const int CornerButton  = 30;
        public const int CornerPill    = 28;
        public const int CornerSmall   = 14;

        // ===== Helpers =====

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        public static Color With(this Color c, float a)
        {
            c.a = a;
            return c;
        }

        public static Color Lerp(Color a, Color b, float t)
        {
            return new Color(
                Mathf.Lerp(a.r, b.r, t),
                Mathf.Lerp(a.g, b.g, t),
                Mathf.Lerp(a.b, b.b, t),
                Mathf.Lerp(a.a, b.a, t));
        }

        public static Image SetRoundedBg(GameObject go, int radius, Color color)
        {
            var img = go.GetComponent<Image>();
            if (img == null) img = go.AddComponent<Image>();
            img.sprite = MergeSprites.RoundedRect(radius);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
            img.color = color;
            return img;
        }

        public static void StyleButton(Button btn, Color baseColor)
        {
            var colors = btn.colors;
            colors.normalColor = baseColor;
            colors.highlightedColor = Lerp(baseColor, Color.white, 0.16f);
            colors.pressedColor = Lerp(baseColor, Color.black, 0.18f);
            colors.selectedColor = baseColor;
            colors.disabledColor = Lerp(baseColor, new Color(0.72f, 0.62f, 0.55f), 0.65f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
        }

        public static Color ButtonText(Color baseColor)
        {
            float luminance = baseColor.r * 0.299f + baseColor.g * 0.587f + baseColor.b * 0.114f;
            return luminance > 0.68f ? TextPrimary : Color.white;
        }

        public static void FitText(Text text, int minSize = 14, bool wrap = false)
        {
            if (text == null) return;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Clamp(minSize, 8, Mathf.Max(8, text.fontSize));
            text.resizeTextMaxSize = Mathf.Max(text.fontSize, text.resizeTextMinSize);
            text.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
        }

        public static Color EraAccent(Era era)
        {
            switch (era)
            {
                case Era.Prehistory: return Hex("#D65A2E");
                case Era.Antiquity: return Hex("#7FA45A");
                case Era.MiddleAges: return Hex("#5BB9D6");
                case Era.Industrial: return Hex("#58A85D");
                case Era.Modernity: return Hex("#A76DFF");
                default: return Warning;
            }
        }

        public static Color ObjectAccent(MergeObjectData data)
        {
            if (data == null) return Warning;

            Color c = data.bodyColor;
            bool mostlyWhite = c.r > 0.92f && c.g > 0.92f && c.b > 0.92f;
            return mostlyWhite ? EraAccent(data.era) : c;
        }

        public static Color TileFace(MergeObjectData data)
        {
            return TileFaceForLevel(data != null ? data.level : 1);
        }

        public static Color TileFaceForLevel(int level)
        {
            int safeLevel = Mathf.Max(1, level);
            int index = (safeLevel - 1) % TileFaces.Length;
            int cycle = (safeLevel - 1) / TileFaces.Length;
            Color face = TileFaces[index];
            if (cycle > 0) face = Lerp(face, Color.white, Mathf.Clamp01(cycle * 0.06f));
            return face;
        }

        public static Color TileBorder(Color face)
        {
            return Lerp(face, Color.black, 0.22f);
        }

        public static Color TileText(Color face)
        {
            float luminance = face.r * 0.299f + face.g * 0.587f + face.b * 0.114f;
            return luminance > 0.66f ? TextPrimary : Color.white;
        }

        public static string MergeValueLabel(MergeObjectData data)
        {
            return MergeValueLabelForLevel(data != null ? data.level : 1);
        }

        public static string MergeValueLabelForLevel(int level)
        {
            double value = System.Math.Pow(2d, Mathf.Max(1, level));
            if (value < 100000d) return value.ToString("0", CultureInfo.InvariantCulture);
            if (value < 1000000d) return $"{(value / 1000d).ToString(value >= 100000d ? "0" : "0.#", CultureInfo.InvariantCulture)}K";
            if (value < 1000000000d) return $"{(value / 1000000d).ToString(value >= 100000000d ? "0" : "0.#", CultureInfo.InvariantCulture)}M";
            return $"{(value / 1000000000d).ToString("0.#", CultureInfo.InvariantCulture)}B";
        }

        public static string MergeObjectNameForLevel(int level)
        {
            int index = Mathf.Clamp(level, 1, MergeObjectNames.Length) - 1;
            return MergeObjectNames[index];
        }

        /// Re-apply colour transitions on a button whose base colour has changed at runtime
        /// (e.g. an "Upgrade" button greying out when the player can't afford it).
        public static void ReStyleButton(Button btn, Color newBaseColor)
        {
            var img = btn.targetGraphic as Image;
            if (img != null) img.color = newBaseColor;
            StyleButton(btn, newBaseColor);

            var labels = btn.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < labels.Length; i++)
            {
                if (labels[i] != null) labels[i].color = ButtonText(newBaseColor);
            }
        }

        public static Shadow AddShadow(Component target, float opacity = 0.55f, float dy = -2f)
        {
            var s = target.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0, 0, 0, opacity);
            s.effectDistance = new Vector2(0, dy);
            return s;
        }
    }

    /// Static UI factory shared by every panel. Centralises canvas, backdrop, font lookup,
    /// and common text/button helpers so panel classes can stay focused on layout.
    public static class MergEraUI
    {
        static Font cachedFont;

        public static Font Font
        {
            get
            {
                if (cachedFont == null)
                {
                    cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (cachedFont == null) cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                return cachedFont;
            }
        }

        public static Canvas BuildModalCanvas(GameObject host, string canvasName, int sortingOrder)
        {
            var canvasGO = new GameObject(canvasName);
            canvasGO.transform.SetParent(host.transform, false);
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static GameObject BuildFullscreenRoot(Canvas canvas, string name = "Root")
        {
            var root = new GameObject(name);
            root.transform.SetParent(canvas.transform, false);
            var rt = root.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            root.AddComponent<MergEraSafeArea>();
            return root;
        }

        public static Image BuildBackdrop(Transform parent, Color color, UnityEngine.Events.UnityAction onClick = null)
        {
            var backdrop = new GameObject("Backdrop");
            backdrop.transform.SetParent(parent, false);
            var rt = backdrop.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = backdrop.AddComponent<Image>();
            var backdropArt = MergEraUIArt.ModalBackdrop;
            if (backdropArt != null)
            {
                img.sprite = backdropArt;
                img.color = Color.white;
                img.preserveAspect = false;

                var dim = new GameObject("Dim");
                dim.transform.SetParent(backdrop.transform, false);
                var dimRt = dim.AddComponent<RectTransform>();
                dimRt.anchorMin = Vector2.zero;
                dimRt.anchorMax = Vector2.one;
                dimRt.offsetMin = Vector2.zero;
                dimRt.offsetMax = Vector2.zero;
                var dimImg = dim.AddComponent<Image>();
                dimImg.sprite = MergeSprites.Square;
                dimImg.color = color;
                dimImg.raycastTarget = false;
            }
            else
            {
                img.sprite = MergeSprites.Square;
                img.color = color;
            }

            if (onClick != null)
            {
                var btn = backdrop.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(onClick);
            }
            return img;
        }

        public static Text MakeText(Transform parent, string name, string content,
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
            t.font = Font;
            t.fontSize = size;
            t.color = Color.white;
            t.alignment = align;
            MergEraStyle.FitText(t, Mathf.Max(14, size - 14));
            t.raycastTarget = false;
            return t;
        }

        public static Button MakeButton(Transform parent, string name, string label,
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
            MergEraStyle.AddShadow(bg, 0.18f, -3f);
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
            t.font = Font;
            t.fontSize = fontSize;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = MergEraStyle.ButtonText(bgColor);
            t.fontStyle = FontStyle.Bold;
            MergEraStyle.FitText(t, Mathf.Max(16, fontSize - 18));
            t.raycastTarget = false;
            return btn;
        }

        public static Button MakeCloseButton(Transform parent, UnityEngine.Events.UnityAction onClick)
        {
            return MakeButton(parent, "Close", "X",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-34f, -34f), new Vector2(72f, 72f), 42,
                MergEraStyle.BgElevated, onClick);
        }
    }

    public abstract class ModalPanel : MonoBehaviour
    {
        protected Canvas canvas;
        protected GameObject root;
        protected bool isOpen;
        protected float resumeTimeScale = 1f;

        protected virtual bool PausesGame => true;

        protected void InitializeModal(string canvasName, int sortingOrder)
        {
            canvas = MergEraUI.BuildModalCanvas(gameObject, canvasName, sortingOrder);
            root = MergEraUI.BuildFullscreenRoot(canvas);
            BuildLayout();
            Hide();
        }

        protected abstract void BuildLayout();
        protected virtual void OnShow() {}
        protected virtual void OnHide() {}

        public virtual void Show()
        {
            if (!isOpen)
            {
                if (PausesGame)
                {
                    resumeTimeScale = Time.timeScale == 0f ? 1f : Time.timeScale;
                    Time.timeScale = 0f;
                }
                isOpen = true;
            }
            if (root != null) root.SetActive(true);
            OnShow();
        }

        public virtual void Hide()
        {
            if (isOpen)
            {
                if (PausesGame) Time.timeScale = resumeTimeScale;
                isOpen = false;
            }
            if (root != null) root.SetActive(false);
            OnHide();
        }

        public void Toggle()
        {
            if (isOpen) Hide();
            else Show();
        }
    }

    public static class RewardFormatter
    {
        public static string Format(int coins, int gems, string boosterId, int boosterCount, string fallback = null)
        {
            string fb = fallback ?? MergEraLocale.Get("reward.fallback");
            string s = "";
            if (coins > 0) s += MergEraLocale.Format("reward.coins_format", coins.ToString("N0"));
            if (gems > 0) s += (s.Length > 0 ? "  /  " : "") + MergEraLocale.Format("reward.gems_format", gems);
            if (!string.IsNullOrEmpty(boosterId) && boosterCount > 0)
            {
                var booster = Boosters.Find(boosterId);
                string name = booster != null ? booster.name : boosterId;
                s += (s.Length > 0 ? "  /  " : "") + MergEraLocale.Format("reward.booster_format", boosterCount, name);
            }
            return string.IsNullOrEmpty(s) ? fb : s;
        }

        public static string Format(DailyQuestDef def) =>
            def == null ? MergEraLocale.Get("reward.fallback") : Format(def.rewardCoins, def.rewardGems, def.rewardBoosterId, def.rewardBoosterCount);

        public static string Format(AchievementDef def) =>
            def == null ? MergEraLocale.Get("reward.fallback") : Format(def.rewardCoins, def.rewardGems, def.rewardBoosterId, def.rewardBoosterCount);
    }

    [System.Serializable]
    public class AchievementDef
    {
        public string id;
        public string title;
        public string description;
        public string statKey;
        public int target;
        public int rewardCoins;
        public int rewardGems;
        public string rewardBoosterId;
        public int rewardBoosterCount;
        public string iconGlyph;
        public Color accentColor;
    }

    public static class AchievementStat
    {
        public const string LevelsWon     = "levels_won";
        public const string TotalMerges   = "total_merges";
        public const string BestCombo     = "best_combo";
        public const string ThreeStarWins = "three_star_wins";
        public const string CoinsEarned   = "coins_earned";
        public const string HighestEra    = "highest_era";
    }

    public static class Achievements
    {
        public static readonly AchievementDef[] All =
        {
            new AchievementDef {
                id = "wins_10",
                title = "Getting Started",
                description = "Win {1} levels  ({0}/{1})",
                statKey = AchievementStat.LevelsWon, target = 10,
                rewardCoins = 500, rewardGems = 10,
                iconGlyph = "W", accentColor = new Color(0.30f, 0.78f, 0.95f),
            },
            new AchievementDef {
                id = "wins_25",
                title = "Nest Defender",
                description = "Win {1} levels  ({0}/{1})",
                statKey = AchievementStat.LevelsWon, target = 25,
                rewardCoins = 1200, rewardGems = 20,
                iconGlyph = "W", accentColor = new Color(0.30f, 0.78f, 0.95f),
            },
            new AchievementDef {
                id = "wins_100",
                title = "Seasoned Player",
                description = "Win {1} levels  ({0}/{1})",
                statKey = AchievementStat.LevelsWon, target = 100,
                rewardCoins = 5000, rewardGems = 100,
                iconGlyph = "W", accentColor = new Color(0.30f, 0.78f, 0.95f),
            },
            new AchievementDef {
                id = "wins_250",
                title = "Dragon Vanguard",
                description = "Win {1} levels  ({0}/{1})",
                statKey = AchievementStat.LevelsWon, target = 250,
                rewardCoins = 15000, rewardGems = 180,
                rewardBoosterId = Boosters.Hammer, rewardBoosterCount = 2,
                iconGlyph = "W", accentColor = new Color(0.30f, 0.78f, 0.95f),
            },
            new AchievementDef {
                id = "merges_100",
                title = "Merge Apprentice",
                description = "Make {1} merges  ({0}/{1})",
                statKey = AchievementStat.TotalMerges, target = 100,
                rewardCoins = 300, rewardGems = 5,
                iconGlyph = "M", accentColor = new Color(0.55f, 0.85f, 0.45f),
            },
            new AchievementDef {
                id = "merges_500",
                title = "Scale Shaper",
                description = "Make {1} merges  ({0}/{1})",
                statKey = AchievementStat.TotalMerges, target = 500,
                rewardCoins = 1200, rewardGems = 20,
                iconGlyph = "M", accentColor = new Color(0.55f, 0.85f, 0.45f),
            },
            new AchievementDef {
                id = "merges_1000",
                title = "Merge Master",
                description = "Make {1} merges  ({0}/{1})",
                statKey = AchievementStat.TotalMerges, target = 1000,
                rewardCoins = 3000, rewardGems = 50,
                rewardBoosterId = Boosters.MagicMerge, rewardBoosterCount = 2,
                iconGlyph = "M", accentColor = new Color(0.55f, 0.85f, 0.45f),
            },
            new AchievementDef {
                id = "merges_5000",
                title = "Ancient Forger",
                description = "Make {1} merges  ({0}/{1})",
                statKey = AchievementStat.TotalMerges, target = 5000,
                rewardCoins = 12000, rewardGems = 160,
                rewardBoosterId = Boosters.MagicMerge, rewardBoosterCount = 4,
                iconGlyph = "M", accentColor = new Color(0.55f, 0.85f, 0.45f),
            },
            new AchievementDef {
                id = "combo_3",
                title = "Combo Builder",
                description = "Reach a combo of x{1}  (best x{0})",
                statKey = AchievementStat.BestCombo, target = 3,
                rewardCoins = 200, rewardGems = 10,
                iconGlyph = "C", accentColor = new Color(0.95f, 0.55f, 0.30f),
            },
            new AchievementDef {
                id = "combo_5",
                title = "Combo Master",
                description = "Reach a combo of x{1}  (best x{0})",
                statKey = AchievementStat.BestCombo, target = 5,
                rewardCoins = 2000, rewardGems = 50,
                rewardBoosterId = Boosters.PowerStart, rewardBoosterCount = 2,
                iconGlyph = "C", accentColor = new Color(0.95f, 0.55f, 0.30f),
            },
            new AchievementDef {
                id = "combo_7",
                title = "Chain Fury",
                description = "Reach a combo of x{1}  (best x{0})",
                statKey = AchievementStat.BestCombo, target = 7,
                rewardCoins = 6000, rewardGems = 100,
                rewardBoosterId = Boosters.PowerStart, rewardBoosterCount = 3,
                iconGlyph = "C", accentColor = new Color(0.95f, 0.55f, 0.30f),
            },
            new AchievementDef {
                id = "combo_10",
                title = "Inferno Flow",
                description = "Reach a combo of x{1}  (best x{0})",
                statKey = AchievementStat.BestCombo, target = 10,
                rewardCoins = 12000, rewardGems = 180,
                rewardBoosterId = Boosters.MagicMerge, rewardBoosterCount = 3,
                iconGlyph = "C", accentColor = new Color(0.95f, 0.55f, 0.30f),
            },
            new AchievementDef {
                id = "three_star_5",
                title = "Star Collector",
                description = "Get 3 stars on {1} levels  ({0}/{1})",
                statKey = AchievementStat.ThreeStarWins, target = 5,
                rewardCoins = 500, rewardGems = 20,
                iconGlyph = "*", accentColor = new Color(0.95f, 0.78f, 0.30f),
            },
            new AchievementDef {
                id = "three_star_10",
                title = "Perfect Hunter",
                description = "Get 3 stars on {1} levels  ({0}/{1})",
                statKey = AchievementStat.ThreeStarWins, target = 10,
                rewardCoins = 1200, rewardGems = 40,
                iconGlyph = "*", accentColor = new Color(0.95f, 0.78f, 0.30f),
            },
            new AchievementDef {
                id = "three_star_25",
                title = "Star Hoarder",
                description = "Get 3 stars on {1} levels  ({0}/{1})",
                statKey = AchievementStat.ThreeStarWins, target = 25,
                rewardCoins = 2500, rewardGems = 100,
                rewardBoosterId = Boosters.ExtraDestroys, rewardBoosterCount = 3,
                iconGlyph = "*", accentColor = new Color(0.95f, 0.78f, 0.30f),
            },
            new AchievementDef {
                id = "three_star_50",
                title = "Celestial Clutch",
                description = "Get 3 stars on {1} levels  ({0}/{1})",
                statKey = AchievementStat.ThreeStarWins, target = 50,
                rewardCoins = 7000, rewardGems = 180,
                rewardBoosterId = Boosters.ExtraDestroys, rewardBoosterCount = 5,
                iconGlyph = "*", accentColor = new Color(0.95f, 0.78f, 0.30f),
            },
            new AchievementDef {
                id = "era_2",
                title = "Wyvern Scout",
                description = "Reach {1} different eras  ({0}/{1})",
                statKey = AchievementStat.HighestEra, target = 2,
                rewardCoins = 700, rewardGems = 20,
                iconGlyph = "E", accentColor = new Color(0.85f, 0.50f, 0.95f),
            },
            new AchievementDef {
                id = "era_3",
                title = "Era Explorer",
                description = "Reach {1} different eras  ({0}/{1})",
                statKey = AchievementStat.HighestEra, target = 3,
                rewardCoins = 1000, rewardGems = 30,
                iconGlyph = "E", accentColor = new Color(0.85f, 0.50f, 0.95f),
            },
            new AchievementDef {
                id = "era_4",
                title = "Hydra Trailblazer",
                description = "Reach {1} different eras  ({0}/{1})",
                statKey = AchievementStat.HighestEra, target = 4,
                rewardCoins = 3500, rewardGems = 80,
                rewardBoosterId = Boosters.Hammer, rewardBoosterCount = 1,
                iconGlyph = "E", accentColor = new Color(0.85f, 0.50f, 0.95f),
            },
            new AchievementDef {
                id = "era_5",
                title = "Era Conqueror",
                description = "Reach every era  ({0}/{1})",
                statKey = AchievementStat.HighestEra, target = 5,
                rewardCoins = 10000, rewardGems = 250,
                rewardBoosterId = Boosters.Hammer, rewardBoosterCount = 3,
                iconGlyph = "E", accentColor = new Color(0.85f, 0.50f, 0.95f),
            },
            new AchievementDef {
                id = "coins_5k",
                title = "Treasurer",
                description = "Earn {1} coins  ({0}/{1})",
                statKey = AchievementStat.CoinsEarned, target = 5000,
                rewardCoins = 500, rewardGems = 10,
                iconGlyph = "$", accentColor = new Color(1f, 0.40f, 0.55f),
            },
            new AchievementDef {
                id = "coins_25k",
                title = "Hoard Builder",
                description = "Earn {1} coins  ({0}/{1})",
                statKey = AchievementStat.CoinsEarned, target = 25000,
                rewardCoins = 2000, rewardGems = 40,
                iconGlyph = "$", accentColor = new Color(1f, 0.40f, 0.55f),
            },
            new AchievementDef {
                id = "coins_50k",
                title = "Mogul",
                description = "Earn {1} coins  ({0}/{1})",
                statKey = AchievementStat.CoinsEarned, target = 50000,
                rewardCoins = 5000, rewardGems = 100,
                iconGlyph = "$", accentColor = new Color(1f, 0.40f, 0.55f),
            },
            new AchievementDef {
                id = "coins_100k",
                title = "Dragon Hoard",
                description = "Earn {1} coins  ({0}/{1})",
                statKey = AchievementStat.CoinsEarned, target = 100000,
                rewardCoins = 10000, rewardGems = 180,
                rewardBoosterId = Boosters.Hammer, rewardBoosterCount = 2,
                iconGlyph = "$", accentColor = new Color(1f, 0.40f, 0.55f),
            },
        };

        public static AchievementDef Find(string id)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].id == id) return All[i];
            return null;
        }
    }

    public class AchievementsPanel : ModalPanel
    {
        public PlayerProfile profile;

        Transform cardHost;
        ScrollRect scrollRect;

        void Start()
        {
            if (profile == null) profile = PlayerProfile.Instance != null ? PlayerProfile.Instance : FindAnyObjectByType<PlayerProfile>();
            InitializeModal("AchievementsCanvas", 1295);
            if (profile != null)
            {
                profile.OnAchievementClaimed += HandleRefresh;
                profile.OnLifetimeStatsChanged += HandleRefresh;
            }
        }

        void OnDestroy()
        {
            if (profile != null)
            {
                profile.OnAchievementClaimed -= HandleRefresh;
                profile.OnLifetimeStatsChanged -= HandleRefresh;
            }
        }

        void HandleRefresh()
        {
            if (isOpen) Refresh();
        }

        protected override void OnShow()
        {
            Refresh();
            if (scrollRect != null) scrollRect.verticalNormalizedPosition = 1f;
        }

        void Refresh()
        {
            if (cardHost == null || profile == null) return;
            for (int i = cardHost.childCount - 1; i >= 0; i--)
            {
                var child = cardHost.GetChild(i);
                if (Application.isPlaying) Object.Destroy(child.gameObject);
                else Object.DestroyImmediate(child.gameObject);
            }

            var defs = Achievements.All;
            for (int i = 0; i < defs.Length; i++)
                BuildAchievementCard(defs[i]);
        }

        void BuildAchievementCard(AchievementDef def)
        {
            int current = profile.GetAchievementStat(def.statKey);
            bool complete = current >= def.target;
            bool claimed = profile.IsAchievementClaimed(def.id);

            var card = new GameObject($"Ach_{def.id}");
            card.transform.SetParent(cardHost, false);
            var rt = card.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(820f, 194f);

            Color bg = claimed
                ? MergEraStyle.Success.With(0.22f)
                : complete ? MergEraStyle.Gold.With(0.28f) : MergEraStyle.BgElevated.With(0.94f);
            var bgImg = MergEraStyle.SetRoundedBg(card, MergEraStyle.CornerButton, bg);
            MergEraStyle.AddShadow(bgImg, 0.16f, -3f);
            bgImg.raycastTarget = false;

            BuildSwatch(card.transform, def);

            var titleText = MergEraUI.MakeText(card.transform, "Title", LocalizedTitle(def),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(166f, -18f), TextAnchor.UpperLeft, 29,
                new Vector2(420f, 42f));
            titleText.color = MergEraStyle.TextPrimary;
            titleText.fontStyle = FontStyle.Bold;

            string desc = LocalizedDescription(def, Mathf.Min(current, def.target));
            var descText = MergEraUI.MakeText(card.transform, "Desc", desc,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(166f, -59f), TextAnchor.UpperLeft, 22,
                new Vector2(430f, 40f));
            descText.color = MergEraStyle.TextSecondary;

            float fraction = def.target > 0 ? Mathf.Clamp01((float)current / def.target) : 0f;
            Color fillColor = claimed ? MergEraStyle.Success : (complete ? MergEraStyle.Gold : def.accentColor);
            BuildProgressBar(card.transform, fraction, fillColor);

            var rewardText = MergEraUI.MakeText(card.transform, "Reward", RewardFormatter.Format(def),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(166f, 8f), TextAnchor.LowerLeft, 20,
                new Vector2(430f, 32f));
            rewardText.color = MergEraStyle.Gold;
            rewardText.fontStyle = FontStyle.Bold;

            string label;
            Color btnColor;
            bool interactable;
            Sprite statusIcon;
            if (claimed) { label = MergEraLocale.Get("achievement.claimed"); btnColor = MergEraStyle.SuccessDark; interactable = false; statusIcon = MergEraUIArt.Check; }
            else if (complete) { label = MergEraLocale.Get("achievement.claim"); btnColor = MergEraStyle.Success; interactable = true; statusIcon = MergEraUIArt.Claim; }
            else { label = MergEraLocale.Get("achievement.locked"); btnColor = MergEraStyle.BgPlayfield; interactable = false; statusIcon = MergEraUIArt.Lock; }

            var capturedDef = def;
            var btn = BuildStatusButton(card.transform, label, statusIcon, btnColor, interactable, () => OnClaimClicked(capturedDef));
            btn.interactable = interactable;
            if (complete && !claimed) btn.gameObject.AddComponent<UIPulse>();
        }

        static string LocalizedTitle(AchievementDef def)
        {
            string key = $"achievement.{def.id}_title";
            string val = MergEraLocale.Get(key);
            return val == key ? def.title : val;
        }

        static string LocalizedDescription(AchievementDef def, int current)
        {
            string key;
            switch (def.statKey)
            {
                case AchievementStat.LevelsWon:     key = "achievement.wins_format"; break;
                case AchievementStat.TotalMerges:   key = "achievement.merges_format"; break;
                case AchievementStat.BestCombo:     key = "achievement.combo_format"; break;
                case AchievementStat.ThreeStarWins: key = "achievement.three_star_format"; break;
                case AchievementStat.HighestEra:    key = def.target >= 5 ? "achievement.era_all" : "achievement.era_format"; break;
                case AchievementStat.CoinsEarned:   key = "achievement.coins_format"; break;
                default: return string.Format(def.description, current, def.target);
            }
            string template = MergEraLocale.Get(key);
            if (template == key) return string.Format(def.description, current, def.target);
            try { return string.Format(template, current, def.target); }
            catch (System.FormatException) { return template; }
        }

        static void BuildSwatch(Transform parent, AchievementDef def)
        {
            var swatchGo = new GameObject("Swatch");
            swatchGo.transform.SetParent(parent, false);
            var swatchRt = swatchGo.AddComponent<RectTransform>();
            swatchRt.anchorMin = new Vector2(0f, 0.5f);
            swatchRt.anchorMax = new Vector2(0f, 0.5f);
            swatchRt.pivot = new Vector2(0.5f, 0.5f);
            swatchRt.anchoredPosition = new Vector2(80f, 0f);
            swatchRt.sizeDelta = new Vector2(110f, 110f);
            var swatchImg = MergEraStyle.SetRoundedBg(swatchGo, MergEraStyle.CornerButton, def.accentColor.With(0.10f));
            swatchImg.raycastTarget = false;

            var iconGo = new GameObject("BadgeIcon");
            iconGo.transform.SetParent(swatchGo.transform, false);
            var iconRt = iconGo.AddComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = new Vector2(-6f, -6f);
            iconRt.offsetMax = new Vector2(6f, 6f);
            var icon = iconGo.AddComponent<Image>();
            icon.sprite = MergEraUIArt.AchievementBadge(def.statKey);
            icon.color = Color.white;
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            if (icon.sprite == null)
            {
                var glyph = MergEraUI.MakeText(swatchGo.transform, "Glyph", string.IsNullOrEmpty(def.iconGlyph) ? "*" : def.iconGlyph,
                    new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, TextAnchor.MiddleCenter, 64, Vector2.zero);
                glyph.color = MergEraStyle.ButtonText(def.accentColor);
                glyph.fontStyle = FontStyle.Bold;
            }
        }

        static Button BuildStatusButton(Transform parent, string label, Sprite iconSprite, Color bgColor, bool interactable, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject("Claim");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = new Vector2(-22f, 0f);
            rt.sizeDelta = new Vector2(220f, 84f);

            var bg = MergEraStyle.SetRoundedBg(go, MergEraStyle.CornerButton, bgColor);
            MergEraStyle.AddShadow(bg, 0.14f, -3f);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(onClick);
            MergEraStyle.StyleButton(btn, bgColor);
            go.AddComponent<UIButtonPress>();

            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(go.transform, false);
            var iconRt = iconGo.AddComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.anchoredPosition = new Vector2(43f, 0f);
            iconRt.sizeDelta = new Vector2(48f, 48f);
            var icon = iconGo.AddComponent<Image>();
            icon.sprite = iconSprite;
            icon.color = interactable || iconSprite == MergEraUIArt.Check ? Color.white : new Color(1f, 1f, 1f, 0.78f);
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            var text = MergEraUI.MakeText(go.transform, "Label", label,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(36f, 0f), TextAnchor.MiddleCenter, 22, new Vector2(-88f, 0f));
            text.color = Color.white;
            text.fontStyle = FontStyle.Bold;
            MergEraStyle.FitText(text, 14);

            return btn;
        }

        static void BuildProgressBar(Transform parent, float fraction, Color fillColor)
        {
            var trackGo = new GameObject("Track");
            trackGo.transform.SetParent(parent, false);
            var trackRt = trackGo.AddComponent<RectTransform>();
            trackRt.anchorMin = new Vector2(0f, 0f);
            trackRt.anchorMax = new Vector2(1f, 0f);
            trackRt.pivot = new Vector2(0.5f, 0.5f);
            trackRt.anchoredPosition = new Vector2(0f, 50f);
            trackRt.offsetMin = new Vector2(160f, 38f);
            trackRt.offsetMax = new Vector2(-260f, 62f);
            var trackImg = MergEraStyle.SetRoundedBg(trackGo, MergEraStyle.CornerPill, MergEraStyle.BgPlayfield.With(0.55f));
            trackImg.raycastTarget = false;

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(trackGo.transform, false);
            var fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
            fillRt.pivot = new Vector2(0f, 0.5f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            var fillImg = MergEraStyle.SetRoundedBg(fillGo, MergEraStyle.CornerPill, fillColor);
            fillImg.raycastTarget = false;
        }

        void OnClaimClicked(AchievementDef def)
        {
            if (profile == null || def == null) return;
            profile.TryClaimAchievement(def);
        }

        void OnCloseClicked()
        {
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            Hide();
        }

        protected override void BuildLayout()
        {
            MergEraUI.BuildBackdrop(root.transform, new Color(0f, 0f, 0f, 0.75f), OnCloseClicked);

            var card = new GameObject("Card");
            card.transform.SetParent(root.transform, false);
            var cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(940f, 1500f);
            cardRt.anchoredPosition = Vector2.zero;
            var cardBg = card.AddComponent<Image>();
            cardBg.sprite = MergEraUIArt.DragonCardTall != null ? MergEraUIArt.DragonCardTall : MergeSprites.RoundedRect(MergEraStyle.CornerCard);
            cardBg.color = MergEraUIArt.DragonCardTall != null ? Color.white : MergEraStyle.BgSurface;
            cardBg.preserveAspect = false;
            if (MergEraUIArt.DragonCardTall == null) cardBg.type = Image.Type.Sliced;
            MergEraStyle.AddShadow(cardBg, 0.22f, -8f);
            card.AddComponent<UIPopIn>();

            MergEraUI.MakeCloseButton(card.transform, OnCloseClicked);

            var header = MergEraUI.MakeText(card.transform, "Header", MergEraLocale.Get("achievements.header"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -68f), TextAnchor.UpperCenter, 56, new Vector2(800f, 80f));
            header.color = MergEraStyle.Gold;
            header.fontStyle = FontStyle.Bold;
            MergEraStyle.AddShadow(header);

            var subtitle = MergEraUI.MakeText(card.transform, "Subtitle", MergEraLocale.Get("achievements.subtitle"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -148f), TextAnchor.UpperCenter, 24, new Vector2(800f, 40f));
            subtitle.color = MergEraStyle.TextSecondary;

            BuildScrollView(card.transform);
        }

        void BuildScrollView(Transform parent)
        {
            var scrollGo = new GameObject("Scroll");
            scrollGo.transform.SetParent(parent, false);
            var scrollRt = scrollGo.AddComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0.5f, 0.5f);
            scrollRt.anchorMax = new Vector2(0.5f, 0.5f);
            scrollRt.pivot = new Vector2(0.5f, 0.5f);
            scrollRt.sizeDelta = new Vector2(880f, 1180f);
            scrollRt.anchoredPosition = new Vector2(0f, -60f);

            var scrollBgImg = scrollGo.AddComponent<Image>();
            scrollBgImg.color = new Color(0f, 0f, 0f, 0f);
            scrollBgImg.raycastTarget = true;

            scrollRect = scrollGo.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = 30f;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.elasticity = 0.1f;
            scrollRect.inertia = true;

            var viewportGo = new GameObject("Viewport");
            viewportGo.transform.SetParent(scrollGo.transform, false);
            var viewportRt = viewportGo.AddComponent<RectTransform>();
            viewportRt.anchorMin = Vector2.zero;
            viewportRt.anchorMax = Vector2.one;
            viewportRt.pivot = new Vector2(0.5f, 0.5f);
            viewportRt.offsetMin = Vector2.zero;
            viewportRt.offsetMax = Vector2.zero;
            viewportGo.AddComponent<RectMask2D>();

            var contentGo = new GameObject("Content");
            contentGo.transform.SetParent(viewportGo.transform, false);
            var contentRt = contentGo.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(0f, 0f);

            var layout = contentGo.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 20f;
            layout.padding = new RectOffset(0, 0, 10, 10);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = false;
            layout.childControlHeight = false;

            var fitter = contentGo.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = viewportRt;
            scrollRect.content = contentRt;
            cardHost = contentGo.transform;
        }
    }
}
