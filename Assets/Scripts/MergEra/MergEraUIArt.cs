using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MergEra
{
    /// Resource-backed UI art. Every property falls back safely so panels still render while
    /// Unity is importing freshly generated PNGs.
    public static class MergEraUIArt
    {
        const string Root = "MergEra/UI/";
        const string ObjectRoot = "MergEra/Objects";
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        static readonly Dictionary<int, Sprite> ObjectSpriteByLevel = new Dictionary<int, Sprite>();
        static bool objectSpritesLoaded;

        static Sprite Load(string name)
        {
            if (Cache.TryGetValue(name, out var cached)) return cached;

            var sprite = Resources.Load<Sprite>(Root + name);
            if (sprite == null)
            {
                var all = Resources.LoadAll<Sprite>(Root + name);
                if (all != null && all.Length > 0) sprite = all[0];
            }
            Cache[name] = sprite;
            return sprite;
        }

        public static Sprite ModalBackdrop => Load("UI_Backdrop_ModalDragon");
        public static Sprite LevelCompleteBackdrop => Load("UI_Backdrop_LevelComplete");
        public static Sprite DragonCard => Load("UI_Panel_DragonCard");
        public static Sprite DragonCardTall => Load("UI_Panel_DragonCard_Tall");
        public static Sprite HudHeader => Load("UI_HUD_Header_Band");
        public static Sprite HudFooter => Load("UI_HUD_Footer_Band");
        public static Sprite HudDivider => Load("UI_HUD_Divider");
        public static Sprite StarFilled => Load("UI_Icon_Star_Filled");
        public static Sprite StarEmpty => Load("UI_Icon_Star_Empty");
        public static Sprite Coin => Load("UI_Icon_Coin");
        public static Sprite Gem => Load("UI_Icon_Gem");
        public static Sprite Heart => Load("UI_Icon_Heart");
        public static Sprite Map => Load("UI_Icon_Map");
        public static Sprite Pause => Load("UI_Icon_Pause");
        public static Sprite Lair => Load("UI_Icon_Lair");
        public static Sprite Trophy => Load("UI_Icon_Trophy");
        public static Sprite Quest => Load("UI_Icon_Quest");
        public static Sprite Achievement => Load("UI_Icon_Achievement");
        public static Sprite Backup => Load("UI_Icon_Backup");
        public static Sprite Help => Load("UI_Icon_Help");
        public static Sprite Language => Load("UI_Icon_Language");
        public static Sprite Reset => Load("UI_Icon_Reset");
        public static Sprite Resume => Load("UI_Icon_Resume");
        public static Sprite Sound => Load("UI_Icon_Sound");
        public static Sprite Lock => Load("UI_Icon_Lock");
        public static Sprite Claim => Load("UI_Icon_Claim");
        public static Sprite Check => Load("UI_Icon_Check");
        public static Sprite HouseStageSprite(int stage)
        {
            int safeStage = Mathf.Clamp(stage, 0, 6);
            switch (safeStage)
            {
                case 0: return Load("UI_House_Stage_00_Nest");
                case 1: return Load("UI_House_Stage_01_StoneDen");
                case 2: return Load("UI_House_Stage_02_LavaCave");
                case 3: return Load("UI_House_Stage_03_AncientRoost");
                case 4: return Load("UI_House_Stage_04_CrystalVault");
                case 5: return Load("UI_House_Stage_05_DragonKeep");
                default: return Load("UI_House_Stage_06_LegendaryCitadel");
            }
        }

        public static Sprite AchievementWin => Load("UI_Achievement_Win");
        public static Sprite AchievementMerge => Load("UI_Achievement_Merge");
        public static Sprite AchievementCombo => Load("UI_Achievement_Combo");
        public static Sprite AchievementStar => Load("UI_Achievement_Star");
        public static Sprite AchievementEra => Load("UI_Achievement_Era");
        public static Sprite AchievementCoin => Load("UI_Achievement_Coin");

        public static Sprite AchievementBadge(string statKey)
        {
            switch (statKey)
            {
                case "levels_won": return AchievementWin;
                case "total_merges": return AchievementMerge;
                case "best_combo": return AchievementCombo;
                case "three_star_wins": return AchievementStar;
                case "highest_era": return AchievementEra;
                case "coins_earned": return AchievementCoin;
                default: return Achievement;
            }
        }

        public static Sprite MergeObjectSprite(MergeObjectData data)
        {
            if (data == null) return null;
            if (data.sprite != null) return data.sprite;

            EnsureObjectSpritesLoaded();
            return ObjectSpriteByLevel.TryGetValue(data.level, out var sprite) ? sprite : null;
        }

        static void EnsureObjectSpritesLoaded()
        {
            if (objectSpritesLoaded) return;
            objectSpritesLoaded = true;

            var sprites = Resources.LoadAll<Sprite>(ObjectRoot);
            if (sprites == null) return;

            const string prefix = "MergeObject_";
            for (int i = 0; i < sprites.Length; i++)
            {
                var sprite = sprites[i];
                if (sprite == null || string.IsNullOrEmpty(sprite.name)) continue;
                if (!sprite.name.StartsWith(prefix) || sprite.name.Length < prefix.Length + 2) continue;
                if (!int.TryParse(sprite.name.Substring(prefix.Length, 2), out int level)) continue;
                if (!ObjectSpriteByLevel.ContainsKey(level)) ObjectSpriteByLevel[level] = sprite;
            }
        }

        public static Sprite CurrencyIcon(string label)
        {
            if (label == "Coins") return Coin;
            if (label == "Gems") return Gem;
            return null;
        }

        public static void Apply(Image image, Sprite sprite, Color color, bool preserveAspect = false)
        {
            if (image == null || sprite == null) return;
            image.sprite = sprite;
            image.color = color;
            image.preserveAspect = preserveAspect;
        }
    }
}
