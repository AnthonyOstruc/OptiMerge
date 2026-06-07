using UnityEngine;

namespace MergEra
{
    [System.Serializable]
    public class LevelMilestoneDefinition
    {
        public int winsRequired;        // lifetime level wins needed to hit this milestone
        public string title;            // shown big on the celebration screen
        public string subtitle;         // smaller flavor line
        public int rewardCoins;
        public int rewardGems;
        public int boosterChargesEach;  // applied to every booster in Boosters.All
        public Color accentColor;       // backdrop / trophy tint
    }

    /// Rare lifetime milestones — these fire the full MilestonePanel celebration screen on
    /// top of the routine every-10-wins booster gift. Roughly the same cadence as a Candy
    /// Crush "you've finished an episode" payout.
    public static class LevelMilestones
    {
        public static readonly LevelMilestoneDefinition[] All =
        {
            new LevelMilestoneDefinition {
                winsRequired = 50,
                title = "50 LEVELS WON",
                subtitle = "Master of the early eras",
                rewardCoins = 2000, rewardGems = 200, boosterChargesEach = 3,
                accentColor = new Color(0.95f, 0.78f, 0.30f), // gold
            },
            new LevelMilestoneDefinition {
                winsRequired = 100,
                title = "CENTURION",
                subtitle = "100 levels conquered",
                rewardCoins = 5000, rewardGems = 500, boosterChargesEach = 5,
                accentColor = new Color(0.55f, 0.85f, 1f),   // sky cyan
            },
            new LevelMilestoneDefinition {
                winsRequired = 250,
                title = "QUARTER MASTER",
                subtitle = "250 victories. You are unstoppable.",
                rewardCoins = 15000, rewardGems = 1500, boosterChargesEach = 10,
                accentColor = new Color(0.85f, 0.50f, 0.95f), // violet
            },
            new LevelMilestoneDefinition {
                winsRequired = 500,
                title = "HERO OF MERGERA",
                subtitle = "500 wins. Legends are made of this.",
                rewardCoins = 50000, rewardGems = 5000, boosterChargesEach = 25,
                accentColor = new Color(1f, 0.40f, 0.55f),   // rose
            },
        };

        /// Returns the milestone the player just crossed (winsBefore < required <= winsAfter)
        /// or null if no special milestone was hit on this win.
        public static LevelMilestoneDefinition CrossedBetween(int winsBefore, int winsAfter)
        {
            for (int i = 0; i < All.Length; i++)
            {
                int need = All[i].winsRequired;
                if (winsBefore < need && winsAfter >= need) return All[i];
            }
            return null;
        }
    }
}
