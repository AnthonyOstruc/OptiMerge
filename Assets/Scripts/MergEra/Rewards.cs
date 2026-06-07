#if false
namespace MergEra
{
    // Import sentinel: remove after Unity picks this script up.
    /// Shared formatter for any reward that pays out coins + gems + a booster gift.
    /// Quests, achievements, and level-complete previews all use the same string layout.
    public static class RewardFormatter
    {
        public static string Format(int coins, int gems, string boosterId, int boosterCount, string fallback = "Reward")
        {
            string s = "";
            if (coins > 0) s += $"+{coins:N0} coins";
            if (gems > 0) s += (s.Length > 0 ? "  ·  " : "") + $"+{gems} gems";
            if (!string.IsNullOrEmpty(boosterId) && boosterCount > 0)
            {
                var booster = Boosters.Find(boosterId);
                string name = booster != null ? booster.name : boosterId;
                s += (s.Length > 0 ? "  ·  " : "") + $"+{boosterCount}x {name}";
            }
            return string.IsNullOrEmpty(s) ? fallback : s;
        }

        public static string Format(DailyQuestDef def) =>
            def == null ? "Reward" : Format(def.rewardCoins, def.rewardGems, def.rewardBoosterId, def.rewardBoosterCount);

        public static string Format(AchievementDef def) =>
            def == null ? "Reward" : Format(def.rewardCoins, def.rewardGems, def.rewardBoosterId, def.rewardBoosterCount);
    }
}
#endif
