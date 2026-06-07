using System;
using UnityEngine;

namespace MergEra
{
    [System.Serializable]
    public class DailyQuestDef
    {
        public string id;
        public string description;   // {0} = current, {1} = target — formatted at display time
        public int target;
        public int rewardCoins;
        public int rewardGems;
        public string rewardBoosterId;  // optional Boosters.* id
        public int rewardBoosterCount;
        public string trackerKey;    // matches one of QuestTracker.* constants
        public bool maxTracker;      // true = "highest value" tracker (combo), false = "accumulator"
    }

    /// Identifiers for the gameplay events that drive quest progress.
    public static class QuestTracker
    {
        public const string LevelsWon = "levels_won";
        public const string TotalMerges = "total_merges";
        public const string BestCombo = "best_combo";
        public const string ThreeStarWins = "three_star_wins";
        public const string CoinsEarned = "coins_earned";
    }

    public static class DailyQuests
    {
        public const int ActiveSlotCount = 3;

        static readonly DailyQuestDef[] Pool =
        {
            new DailyQuestDef {
                id = "win_3",
                description = "Win {0} / {1} levels",
                target = 3, rewardCoins = 500,
                trackerKey = QuestTracker.LevelsWon,
            },
            new DailyQuestDef {
                id = "win_5",
                description = "Win {0} / {1} levels",
                target = 5, rewardCoins = 1000, rewardGems = 5,
                trackerKey = QuestTracker.LevelsWon,
            },
            new DailyQuestDef {
                id = "merge_25",
                description = "Make {0} / {1} merges",
                target = 25, rewardCoins = 300,
                trackerKey = QuestTracker.TotalMerges,
            },
            new DailyQuestDef {
                id = "merge_60",
                description = "Make {0} / {1} merges",
                target = 60, rewardCoins = 800, rewardGems = 10,
                rewardBoosterId = Boosters.ExtraMoves, rewardBoosterCount = 1,
                trackerKey = QuestTracker.TotalMerges,
            },
            new DailyQuestDef {
                id = "combo_3",
                description = "Reach combo x{1}",
                target = 3, rewardCoins = 400, rewardGems = 5,
                trackerKey = QuestTracker.BestCombo, maxTracker = true,
            },
            new DailyQuestDef {
                id = "combo_4",
                description = "Reach combo x{1}",
                target = 4, rewardGems = 15,
                rewardBoosterId = Boosters.PowerStart, rewardBoosterCount = 1,
                trackerKey = QuestTracker.BestCombo, maxTracker = true,
            },
            new DailyQuestDef {
                id = "three_star",
                description = "Get 3 stars on a level",
                target = 1, rewardGems = 20,
                rewardBoosterId = Boosters.ExtraDestroys, rewardBoosterCount = 1,
                trackerKey = QuestTracker.ThreeStarWins,
            },
            new DailyQuestDef {
                id = "earn_500",
                description = "Earn {0} / {1} coins",
                target = 500, rewardCoins = 200, rewardGems = 5,
                trackerKey = QuestTracker.CoinsEarned,
            },
            new DailyQuestDef {
                id = "earn_1500",
                description = "Earn {0} / {1} coins",
                target = 1500, rewardGems = 20,
                trackerKey = QuestTracker.CoinsEarned,
            },
        };

        public static DailyQuestDef Find(string id)
        {
            for (int i = 0; i < Pool.Length; i++)
                if (Pool[i].id == id) return Pool[i];
            return null;
        }

        /// Deterministic 3-quest selection based on the UTC date so all sessions of the
        /// same day see the same quest mix (avoids re-roll exploits across app restarts).
        public static string[] PickForDate(DateTime utcDate)
        {
            string[] result = new string[ActiveSlotCount];
            // Stable seed from the date so a single device gets the same picks regardless
            // of when within the day they open the app.
            int seed = utcDate.Year * 10000 + utcDate.Month * 100 + utcDate.Day;
            var rng = new System.Random(seed);

            // Take ActiveSlotCount distinct picks from the pool.
            var indices = new System.Collections.Generic.List<int>(Pool.Length);
            for (int i = 0; i < Pool.Length; i++) indices.Add(i);
            for (int i = 0; i < ActiveSlotCount && indices.Count > 0; i++)
            {
                int idx = rng.Next(indices.Count);
                result[i] = Pool[indices[idx]].id;
                indices.RemoveAt(idx);
            }
            return result;
        }
    }
}
