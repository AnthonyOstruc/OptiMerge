using UnityEngine;

namespace MergEra
{
    [System.Serializable]
    public class BoosterDefinition
    {
        public string id;
        public string name;
        public string description;
        public int gemCost;
        public Color iconColor;
        public string iconResourcePath;
    }

    /// Pre-level boosters the player can buy with gems on the LevelPreview screen.
    /// Each booster's effect is applied once at challenge start by MergeGameManager.
    public static class Boosters
    {
        public const string ExtraMoves = "extra_moves";
        public const string PowerStart = "power_start";
        public const string ExtraDestroys = "extra_destroys";
        // In-game boosters — fired during a level, not toggled at start.
        public const string MagicMerge = "magic_merge";
        public const string TimeSlow = "time_slow";
        public const string Hammer = "hammer";

        public const float TimeSlowDurationSeconds = 6f;
        public const float TimeSlowMultiplier = 0.3f; // 30% of normal fall speed

        // Tuned so each booster is a meaningful but not game-breaking purchase.
        public const int ExtraMovesAmount = 5;
        public const int PowerStartTierBonus = 1;
        public const int ExtraDestroysAmount = 2;

        /// True for boosters fired during gameplay (vs. toggled at level start in the preview).
        public static bool IsIngame(string id) => id == MagicMerge || id == TimeSlow || id == Hammer;

        public static readonly BoosterDefinition[] All =
        {
            new BoosterDefinition {
                id = ExtraMoves,
                name = "+5 Moves",
                description = "Start with 5 extra moves",
                gemCost = 30,
                iconColor = new Color(0.30f, 0.55f, 0.85f), // Primary
                iconResourcePath = "MergEra/Icons/Booster_ExtraMoves",
            },
            new BoosterDefinition {
                id = PowerStart,
                name = "Power Start",
                description = "Spawns are one tier higher",
                gemCost = 50,
                iconColor = new Color(0.65f, 0.55f, 0.90f), // Accent
                iconResourcePath = "MergEra/Icons/Booster_PowerStart",
            },
            new BoosterDefinition {
                id = ExtraDestroys,
                name = "+2 Destroys",
                description = "2 extra free destroys",
                gemCost = 40,
                iconColor = new Color(0.90f, 0.35f, 0.30f), // Danger
                iconResourcePath = "MergEra/Icons/Booster_ExtraDestroys",
            },
            new BoosterDefinition {
                id = MagicMerge,
                name = "Magic Merge",
                description = "Instantly merge two matching pieces on the board",
                gemCost = 35,
                iconColor = new Color(0.30f, 0.90f, 0.65f), // mint green
                iconResourcePath = "MergEra/Icons/Booster_MagicMerge",
            },
            new BoosterDefinition {
                id = TimeSlow,
                name = "Time Slow",
                description = "Slow the falling piece for 6 seconds",
                gemCost = 30,
                iconColor = new Color(0.55f, 0.75f, 0.95f), // soft sky blue
                iconResourcePath = "MergEra/Icons/Booster_TimeSlow",
            },
            new BoosterDefinition {
                id = Hammer,
                name = "Hammer",
                description = "Tap a placed piece to upgrade it by one tier",
                gemCost = 45,
                iconColor = new Color(0.95f, 0.55f, 0.25f), // hammer orange
                iconResourcePath = "MergEra/Icons/Booster_Hammer",
            },
        };

        public static BoosterDefinition Find(string id)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].id == id) return All[i];
            return null;
        }

        public static Sprite IconFor(string id)
        {
            var def = Find(id);
            if (def == null || string.IsNullOrEmpty(def.iconResourcePath)) return null;

            var sprite = Resources.Load<Sprite>(def.iconResourcePath);
            if (sprite != null) return sprite;

            var sprites = Resources.LoadAll<Sprite>(def.iconResourcePath);
            return sprites != null && sprites.Length > 0 ? sprites[0] : null;
        }
    }

    [System.Serializable]
    public class BoosterPack
    {
        public string boosterId;
        public int charges;
        public int gemCost;
        public string displayName;
        public bool featured;   // visually highlighted in the store as best value
    }

    /// 5-charge packs of each booster, sold in the gem store. Priced ~3.5× the single-use
    /// cost so a 5-pack feels like a meaningful saving over toggling individually.
    public static class BoosterPacks
    {
        public static readonly BoosterPack[] All =
        {
            new BoosterPack {
                boosterId = Boosters.ExtraMoves,
                charges = 5,
                gemCost = 105,
                displayName = "5x +5 Moves",
            },
            new BoosterPack {
                boosterId = Boosters.PowerStart,
                charges = 5,
                gemCost = 175,
                displayName = "5x Power Start",
                featured = true,
            },
            new BoosterPack {
                boosterId = Boosters.ExtraDestroys,
                charges = 5,
                gemCost = 140,
                displayName = "5x +2 Destroys",
            },
            new BoosterPack {
                boosterId = Boosters.MagicMerge,
                charges = 5,
                gemCost = 120,
                displayName = "5x Magic Merge",
            },
            new BoosterPack {
                boosterId = Boosters.TimeSlow,
                charges = 5,
                gemCost = 100,
                displayName = "5x Time Slow",
            },
            new BoosterPack {
                boosterId = Boosters.Hammer,
                charges = 5,
                gemCost = 155,
                displayName = "5x Hammer",
            },
        };
    }
}
