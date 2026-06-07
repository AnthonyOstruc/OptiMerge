#if false
using UnityEngine;

namespace MergEra
{
    // Import sentinel: remove after Unity picks this script up.
    [System.Serializable]
    public class AchievementDef
    {
        public string id;
        public string title;
        public string description;        // shown under the title; {0} = current value, {1} = target
        public string statKey;            // one of AchievementStat.*
        public int target;
        public int rewardCoins;
        public int rewardGems;
        public string rewardBoosterId;
        public int rewardBoosterCount;
        public string iconGlyph;          // single-character glyph rendered in the card swatch
        public Color accentColor;         // swatch and progress-fill tint
    }

    /// Identifies which lifetime counter on PlayerProfile feeds an achievement's progress bar.
    public static class AchievementStat
    {
        public const string LevelsWon     = "levels_won";
        public const string TotalMerges   = "total_merges";
        public const string BestCombo     = "best_combo";
        public const string ThreeStarWins = "three_star_wins";
        public const string CoinsEarned   = "coins_earned";
        public const string HighestEra    = "highest_era";
    }

    /// Static catalog of lifetime achievements. Two tiers per category, twelve total. Progress is
    /// fed automatically by the lifetime counters bumped inside PlayerProfile.IncrementQuestTracker
    /// (wins are bumped separately in RegisterLevelWin). Rewards are claimed once and persist via
    /// PlayerProfile.data.claimedAchievementIds.
    public static class Achievements
    {
        public static readonly AchievementDef[] All =
        {
            // ----- Wins -----
            new AchievementDef {
                id = "wins_10",
                title = "Getting Started",
                description = "Win {1} levels  ({0}/{1})",
                statKey = AchievementStat.LevelsWon, target = 10,
                rewardCoins = 500, rewardGems = 10,
                iconGlyph = "W", accentColor = new Color(0.30f, 0.78f, 0.95f), // cyan
            },
            new AchievementDef {
                id = "wins_100",
                title = "Seasoned Player",
                description = "Win {1} levels  ({0}/{1})",
                statKey = AchievementStat.LevelsWon, target = 100,
                rewardCoins = 5000, rewardGems = 100,
                iconGlyph = "W", accentColor = new Color(0.30f, 0.78f, 0.95f),
            },

            // ----- Merges -----
            new AchievementDef {
                id = "merges_100",
                title = "Merge Apprentice",
                description = "Make {1} merges  ({0}/{1})",
                statKey = AchievementStat.TotalMerges, target = 100,
                rewardCoins = 300, rewardGems = 5,
                iconGlyph = "M", accentColor = new Color(0.55f, 0.85f, 0.45f), // green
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

            // ----- Combo -----
            new AchievementDef {
                id = "combo_3",
                title = "Combo Builder",
                description = "Reach a combo of x{1}  (best x{0})",
                statKey = AchievementStat.BestCombo, target = 3,
                rewardCoins = 200, rewardGems = 10,
                iconGlyph = "C", accentColor = new Color(0.95f, 0.55f, 0.30f), // orange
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

            // ----- Three-star wins -----
            new AchievementDef {
                id = "three_star_5",
                title = "Star Collector",
                description = "Get 3 stars on {1} levels  ({0}/{1})",
                statKey = AchievementStat.ThreeStarWins, target = 5,
                rewardCoins = 500, rewardGems = 20,
                iconGlyph = "*", accentColor = new Color(0.95f, 0.78f, 0.30f), // gold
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

            // ----- Eras reached -----
            // highestEraReached is 0..4 in storage; PlayerProfile.GetAchievementStat exposes
            // it as a 1..5 "eras reached" count so target=3 means the player must have stepped
            // into the third era (Middle Ages).
            new AchievementDef {
                id = "era_3",
                title = "Era Explorer",
                description = "Reach {1} different eras  ({0}/{1})",
                statKey = AchievementStat.HighestEra, target = 3,
                rewardCoins = 1000, rewardGems = 30,
                iconGlyph = "E", accentColor = new Color(0.85f, 0.50f, 0.95f), // violet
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

            // ----- Coins earned -----
            new AchievementDef {
                id = "coins_5k",
                title = "Treasurer",
                description = "Earn {1} coins  ({0}/{1})",
                statKey = AchievementStat.CoinsEarned, target = 5000,
                rewardCoins = 500, rewardGems = 10,
                iconGlyph = "$", accentColor = new Color(1f, 0.40f, 0.55f), // rose
            },
            new AchievementDef {
                id = "coins_50k",
                title = "Mogul",
                description = "Earn {1} coins  ({0}/{1})",
                statKey = AchievementStat.CoinsEarned, target = 50000,
                rewardCoins = 5000, rewardGems = 100,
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
}
#endif
