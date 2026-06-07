using UnityEngine;

namespace MergEra
{
    [System.Serializable]
    public class DailyReward
    {
        public int day;
        public int coins;
        public int gems;
        public int lives;          // discrete lives granted (caps at maxLives)
        public bool fullLifeRefill; // overrides `lives` — fills to max
        public bool isBig;          // visual flag — day 7 spans wider in the panel
        public string title;
    }

    public static class DailyRewards
    {
        public const int CycleLength = 7;

        static readonly DailyReward[] Rewards =
        {
            new DailyReward { day = 1, coins = 200,                                                title = "Day 1" },
            new DailyReward { day = 2, coins = 300, lives = 1,                                     title = "Day 2" },
            new DailyReward { day = 3, coins = 500,                                                title = "Day 3" },
            new DailyReward { day = 4, coins = 800, gems = 5,                                      title = "Day 4" },
            new DailyReward { day = 5, coins = 1200, lives = 2,                                    title = "Day 5" },
            new DailyReward { day = 6, coins = 1800, gems = 15,                                    title = "Day 6" },
            new DailyReward { day = 7, coins = 3000, gems = 30, fullLifeRefill = true, isBig = true, title = "MEGA REWARD" },
        };

        public static DailyReward For(int day)
        {
            int idx = Mathf.Clamp(day, 1, CycleLength) - 1;
            return Rewards[idx];
        }

        /// Returns all 7 entries in order (1..7). Used by the panel for rendering.
        public static DailyReward[] All => Rewards;
    }
}
