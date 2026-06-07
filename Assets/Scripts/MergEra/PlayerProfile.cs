using System;
using System.Globalization;
using UnityEngine;

namespace MergEra
{
    /// Persistent profile: total XP, current player level, coins, gems, house stage.
    /// Survives across game-over and quit via PlayerPrefs JSON.
    public class PlayerProfile : MonoBehaviour
    {
        public static PlayerProfile Instance { get; private set; }

        const string PrefsKey = "MergEra.PlayerProfile.v1";

        [System.Serializable]
        public class Data
        {
            public int totalXp;
            public int level = 1;
            public int xpIntoLevel;
            public int coins;
            public int gems = 100; // bootstrap gift so the player can try Chaos Swap features
            public int houseStage;
            public int bestSessionScore;
            public bool tutorialShown;
            public int currentChallengeLevel = 1;
            public int highestChallengeLevel = 1;
            public int[] challengeStars;
            public int lives = 5;
            public int maxLives = 5;
            public string nextLifeUtc = "";        // ISO 8601; empty when lives are full
            public int refillLivesGemCost = 50;    // price for a full refill

            // Daily reward state.
            public string lastDailyClaimUtc = "";  // ISO 8601 timestamp of the last claim
            public int dailyStreakDay = 0;         // last claimed day (1..7); 0 = never claimed
            public int dailyClaimsTotal = 0;       // lifetime claim counter

            // Highest era index the player has unlocked (0..4). -1 = none yet.
            public int highestEraReached = -1;

            // Daily quest state. Three active quest slots, each with progress + claimed flag.
            public string[] activeQuestIds = new string[3];
            public int[] activeQuestProgress = new int[3];
            public bool[] activeQuestClaimed = new bool[3];
            public string lastQuestRefreshUtc = "";

            // Booster inventory — parallel arrays keyed by Boosters.* IDs.
            public string[] boosterInventoryIds;
            public int[] boosterInventoryCounts;

            // Lifetime stats — used to trigger milestone rewards and gate achievements.
            public int lifetimeLevelWins;
            public int lastMilestoneRewardedAt; // last lifetimeLevelWins value that paid out
            public int lifetimeMerges;
            public int lifetimeBestCombo;
            public int lifetimeThreeStarWins;
            public int lifetimeCoinsEarned;

            // Claimed achievement ids — flat array of strings.
            public string[] claimedAchievementIds;

            // Language code ("en", "fr"). Empty on first launch — bootstrap resolves it from
            // the device language and writes it back so the choice persists.
            public string language = "";
        }

        public const int LevelWinMilestoneEvery = 10;

        public const double RegenIntervalMinutes = 30.0;

        public Data data = new Data();

        public System.Action<int> OnXpChanged;      // xpIntoLevel
        public System.Action<int, int> OnLevelUp;   // newLevel, coinReward
        public System.Action<int> OnCoinsChanged;
        public System.Action<int> OnGemsChanged;
        public System.Action<int> OnHouseStageChanged;
        public System.Action<int> OnChallengeLevelChanged;
        public System.Action<int> OnLivesChanged;
        public System.Action<DailyReward> OnDailyClaimed;
        public System.Action<int> OnNewEraReached; // fired when highestEraReached advances
        public System.Action OnDailyQuestsChanged; // fired when quest slots refresh, advance, or are claimed
        public System.Action OnLifetimeStatsChanged; // fired when an achievement-feeding lifetime counter ticks
        public System.Action OnAchievementClaimed;   // fired when an achievement reward is collected
        public System.Action OnBoosterInventoryChanged;
        public System.Action<string, int> OnBoosterGifted; // boosterId, amount — for toast-style HUD feedback
        public System.Action<LevelMilestoneDefinition> OnLevelMilestoneReached;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            Load();
            RefreshLives();
            RefreshDailyQuests();
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus) { RefreshLives(); RefreshDailyQuests(); }
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused) { RefreshLives(); RefreshDailyQuests(); }
        }

        public int XpRequiredForNextLevel() => XpRequiredForLevel(data.level);

        /// Linear curve: level N → N+1 needs 100 * N XP. Easy to reason about and quick to verify.
        public static int XpRequiredForLevel(int level) => 100 * Mathf.Max(1, level);

        public void AddXp(int amount)
        {
            if (amount <= 0) return;
            data.totalXp += amount;
            data.xpIntoLevel += amount;
            OnXpChanged?.Invoke(data.xpIntoLevel);

            while (data.xpIntoLevel >= XpRequiredForNextLevel())
            {
                data.xpIntoLevel -= XpRequiredForNextLevel();
                data.level += 1;
                int reward = CoinsForLevelUp(data.level);
                data.coins += reward;
                OnLevelUp?.Invoke(data.level, reward);
                OnCoinsChanged?.Invoke(data.coins);
                OnXpChanged?.Invoke(data.xpIntoLevel);
                if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayLevelUp();
            }
            Save();
        }

        public bool SpendCoins(int amount)
        {
            if (amount <= 0 || data.coins < amount) return false;
            data.coins -= amount;
            OnCoinsChanged?.Invoke(data.coins);
            Save();
            return true;
        }

        public bool SpendGems(int amount)
        {
            if (amount <= 0 || data.gems < amount) return false;
            data.gems -= amount;
            OnGemsChanged?.Invoke(data.gems);
            Save();
            return true;
        }

        public void GrantGems(int amount)
        {
            if (amount <= 0) return;
            data.gems += amount;
            OnGemsChanged?.Invoke(data.gems);
            Save();
        }

        // ===== Lives =====

        /// Refill lives based on the real-world time that has elapsed since the last save.
        /// Called on Awake, on app focus/resume, and any time we read the lives count externally.
        public void RefreshLives()
        {
            EnsureLivesData();

            if (data.lives >= data.maxLives)
            {
                if (!string.IsNullOrEmpty(data.nextLifeUtc))
                {
                    data.nextLifeUtc = "";
                    Save();
                }
                return;
            }

            if (string.IsNullOrEmpty(data.nextLifeUtc))
            {
                data.nextLifeUtc = (DateTime.UtcNow + TimeSpan.FromMinutes(RegenIntervalMinutes))
                    .ToString("O", CultureInfo.InvariantCulture);
                Save();
                return;
            }

            if (!DateTime.TryParse(data.nextLifeUtc, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out var next)) return;

            bool changed = false;
            var now = DateTime.UtcNow;
            while (now >= next && data.lives < data.maxLives)
            {
                data.lives++;
                next = next + TimeSpan.FromMinutes(RegenIntervalMinutes);
                changed = true;
            }

            if (data.lives >= data.maxLives) data.nextLifeUtc = "";
            else data.nextLifeUtc = next.ToString("O", CultureInfo.InvariantCulture);

            if (changed)
            {
                OnLivesChanged?.Invoke(data.lives);
                Save();
            }
        }

        /// Spend 1 life. Returns false (and shows no side-effects) if the player is out.
        public bool TryConsumeLife()
        {
            RefreshLives();
            if (data.lives <= 0) return false;

            // If we were at max before consuming, kick off the regen timer now.
            if (data.lives == data.maxLives)
            {
                data.nextLifeUtc = (DateTime.UtcNow + TimeSpan.FromMinutes(RegenIntervalMinutes))
                    .ToString("O", CultureInfo.InvariantCulture);
            }
            data.lives--;
            OnLivesChanged?.Invoke(data.lives);
            Save();
            return true;
        }

        /// Grant a single life (rewarded ad reward, for example).
        public void GrantLife()
        {
            RefreshLives();
            if (data.lives >= data.maxLives) return;
            data.lives++;
            if (data.lives >= data.maxLives) data.nextLifeUtc = "";
            OnLivesChanged?.Invoke(data.lives);
            Save();
        }

        public void GrantFullLives()
        {
            data.lives = data.maxLives;
            data.nextLifeUtc = "";
            OnLivesChanged?.Invoke(data.lives);
            Save();
        }

        public bool TryRefillLivesWithGems()
        {
            if (data.lives >= data.maxLives) return false;
            if (!SpendGems(data.refillLivesGemCost)) return false;
            GrantFullLives();
            return true;
        }

        /// Time until the next individual life regenerates. Zero if lives are already full.
        public TimeSpan TimeUntilNextLife()
        {
            EnsureLivesData();
            if (data.lives >= data.maxLives) return TimeSpan.Zero;
            if (string.IsNullOrEmpty(data.nextLifeUtc)) return TimeSpan.FromMinutes(RegenIntervalMinutes);
            if (!DateTime.TryParse(data.nextLifeUtc, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out var next)) return TimeSpan.Zero;
            var remaining = next - DateTime.UtcNow;
            return remaining < TimeSpan.Zero ? TimeSpan.Zero : remaining;
        }

        /// Time until the player is fully refilled (next life + remaining * interval).
        public TimeSpan TimeUntilFullLives()
        {
            EnsureLivesData();
            if (data.lives >= data.maxLives) return TimeSpan.Zero;
            int missing = data.maxLives - data.lives;
            return TimeUntilNextLife() + TimeSpan.FromMinutes(RegenIntervalMinutes * (missing - 1));
        }

        void EnsureLivesData()
        {
            if (data.maxLives <= 0) data.maxLives = 5;
            if (data.refillLivesGemCost <= 0) data.refillLivesGemCost = 50;
            data.lives = Mathf.Clamp(data.lives, 0, data.maxLives);
        }

        // ===== Daily reward =====

        /// True when the player hasn't yet claimed today's reward (UTC date boundary).
        public bool IsDailyRewardAvailable()
        {
            if (string.IsNullOrEmpty(data.lastDailyClaimUtc)) return true;
            if (!DateTime.TryParse(data.lastDailyClaimUtc, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out var lastClaim)) return true;
            return lastClaim.Date < DateTime.UtcNow.Date;
        }

        /// Day (1..7) the player will claim next.
        /// Continues yesterday's streak; resets to 1 if any days were missed.
        public int GetPendingStreakDay()
        {
            if (string.IsNullOrEmpty(data.lastDailyClaimUtc)) return 1;
            if (!DateTime.TryParse(data.lastDailyClaimUtc, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out var lastClaim)) return 1;

            var today = DateTime.UtcNow.Date;
            var lastDate = lastClaim.Date;

            // Already claimed today — the "pending" day is whatever they hold now.
            if (lastDate == today) return Mathf.Clamp(data.dailyStreakDay, 1, DailyRewards.CycleLength);

            // Yesterday's claim → continue the streak.
            if (lastDate == today.AddDays(-1))
            {
                int next = data.dailyStreakDay + 1;
                if (next > DailyRewards.CycleLength) next = 1; // loop the cycle
                return Mathf.Clamp(next, 1, DailyRewards.CycleLength);
            }

            // Missed one or more days — reset.
            return 1;
        }

        public DailyReward PeekTodaysReward()
        {
            return DailyRewards.For(GetPendingStreakDay());
        }

        /// Grant the pending day's reward and advance the streak. No-op if already claimed today.
        // ===== Daily quests =====

        /// Roll a fresh set of quests if we crossed UTC midnight since the last refresh.
        public void RefreshDailyQuests()
        {
            EnsureQuestArrays();

            var today = DateTime.UtcNow.Date;
            DateTime lastRefresh = DateTime.MinValue;
            bool parsed = !string.IsNullOrEmpty(data.lastQuestRefreshUtc)
                && DateTime.TryParse(data.lastQuestRefreshUtc, CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out lastRefresh);

            if (parsed && lastRefresh.Date >= today)
            {
                // Same UTC day — keep existing quests + progress.
                return;
            }

            // New day → fresh picks, zero progress, clear claimed flags.
            var picks = DailyQuests.PickForDate(today);
            for (int i = 0; i < DailyQuests.ActiveSlotCount; i++)
            {
                data.activeQuestIds[i] = i < picks.Length ? picks[i] : null;
                data.activeQuestProgress[i] = 0;
                data.activeQuestClaimed[i] = false;
            }
            data.lastQuestRefreshUtc = today.ToString("O", CultureInfo.InvariantCulture);
            OnDailyQuestsChanged?.Invoke();
            Save();
        }

        /// Add `amount` progress to every active quest whose trackerKey matches. Use for
        /// accumulator-style trackers (LevelsWon, TotalMerges, CoinsEarned, ThreeStarWins).
        public void IncrementQuestTracker(string trackerKey, int amount = 1)
        {
            if (string.IsNullOrEmpty(trackerKey) || amount <= 0) return;
            EnsureQuestArrays();
            RefreshDailyQuests(); // make sure we're tracking against today's quests

            bool lifetimeChanged = BumpLifetimeForIncrement(trackerKey, amount);

            bool questChanged = false;
            for (int i = 0; i < data.activeQuestIds.Length; i++)
            {
                var def = DailyQuests.Find(data.activeQuestIds[i]);
                if (def == null || def.trackerKey != trackerKey || def.maxTracker) continue;
                if (data.activeQuestProgress[i] >= def.target) continue; // already complete
                data.activeQuestProgress[i] = Mathf.Min(def.target, data.activeQuestProgress[i] + amount);
                questChanged = true;
            }
            if (questChanged) OnDailyQuestsChanged?.Invoke();
            if (lifetimeChanged) OnLifetimeStatsChanged?.Invoke();
            if (questChanged || lifetimeChanged) Save();
        }

        /// Set the quest progress to `value` if it's higher than the current — used for
        /// max-style trackers (BestCombo).
        public void SetQuestTrackerMax(string trackerKey, int value)
        {
            if (string.IsNullOrEmpty(trackerKey) || value <= 0) return;
            EnsureQuestArrays();
            RefreshDailyQuests();

            bool lifetimeChanged = BumpLifetimeForMax(trackerKey, value);

            bool questChanged = false;
            for (int i = 0; i < data.activeQuestIds.Length; i++)
            {
                var def = DailyQuests.Find(data.activeQuestIds[i]);
                if (def == null || def.trackerKey != trackerKey || !def.maxTracker) continue;
                int capped = Mathf.Min(def.target, value);
                if (capped > data.activeQuestProgress[i])
                {
                    data.activeQuestProgress[i] = capped;
                    questChanged = true;
                }
            }
            if (questChanged) OnDailyQuestsChanged?.Invoke();
            if (lifetimeChanged) OnLifetimeStatsChanged?.Invoke();
            if (questChanged || lifetimeChanged) Save();
        }

        bool BumpLifetimeForIncrement(string trackerKey, int amount)
        {
            switch (trackerKey)
            {
                case QuestTracker.TotalMerges:
                    data.lifetimeMerges += amount;
                    return true;
                case QuestTracker.ThreeStarWins:
                    data.lifetimeThreeStarWins += amount;
                    return true;
                case QuestTracker.CoinsEarned:
                    data.lifetimeCoinsEarned += amount;
                    return true;
            }
            return false;
        }

        bool BumpLifetimeForMax(string trackerKey, int value)
        {
            if (trackerKey == QuestTracker.BestCombo && value > data.lifetimeBestCombo)
            {
                data.lifetimeBestCombo = value;
                return true;
            }
            return false;
        }

        public bool IsQuestComplete(int slot)
        {
            EnsureQuestArrays();
            if (slot < 0 || slot >= data.activeQuestIds.Length) return false;
            var def = DailyQuests.Find(data.activeQuestIds[slot]);
            if (def == null) return false;
            return data.activeQuestProgress[slot] >= def.target;
        }

        public bool IsQuestClaimed(int slot)
        {
            EnsureQuestArrays();
            if (slot < 0 || slot >= data.activeQuestClaimed.Length) return false;
            return data.activeQuestClaimed[slot];
        }

        public bool TryClaimQuest(int slot)
        {
            EnsureQuestArrays();
            if (!IsQuestComplete(slot) || IsQuestClaimed(slot)) return false;
            var def = DailyQuests.Find(data.activeQuestIds[slot]);
            if (def == null) return false;

            PayoutReward(def.rewardCoins, def.rewardGems, def.rewardBoosterId, def.rewardBoosterCount);
            data.activeQuestClaimed[slot] = true;
            OnDailyQuestsChanged?.Invoke();
            Save();
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayCoin();
            return true;
        }

        /// Shared "+coins +gems +booster" payout used by quests, achievements, and any other
        /// place that hands the player a multi-currency reward bundle. Caller is responsible
        /// for `Save()` and for firing any "claimed" event of its own.
        public void PayoutReward(int coins, int gems, string boosterId, int boosterCount)
        {
            if (coins > 0)
            {
                data.coins += coins;
                OnCoinsChanged?.Invoke(data.coins);
            }
            if (gems > 0)
            {
                data.gems += gems;
                OnGemsChanged?.Invoke(data.gems);
            }
            if (!string.IsNullOrEmpty(boosterId) && boosterCount > 0)
                GiftBooster(boosterId, boosterCount);
        }

        void EnsureQuestArrays()
        {
            int count = DailyQuests.ActiveSlotCount;
            if (data.activeQuestIds == null || data.activeQuestIds.Length != count)
                data.activeQuestIds = new string[count];
            if (data.activeQuestProgress == null || data.activeQuestProgress.Length != count)
                data.activeQuestProgress = new int[count];
            if (data.activeQuestClaimed == null || data.activeQuestClaimed.Length != count)
                data.activeQuestClaimed = new bool[count];
        }

        // ===== Achievements =====

        public int GetAchievementStat(string statKey)
        {
            switch (statKey)
            {
                case AchievementStat.LevelsWon:     return data.lifetimeLevelWins;
                case AchievementStat.TotalMerges:   return data.lifetimeMerges;
                case AchievementStat.BestCombo:     return data.lifetimeBestCombo;
                case AchievementStat.ThreeStarWins: return data.lifetimeThreeStarWins;
                case AchievementStat.CoinsEarned:   return data.lifetimeCoinsEarned;
                // highestEraReached starts at -1 (no era reached); convert to a 0..5 "eras reached" count.
                case AchievementStat.HighestEra:    return Mathf.Max(0, data.highestEraReached + 1);
            }
            return 0;
        }

        public bool IsAchievementClaimed(string id)
        {
            if (string.IsNullOrEmpty(id) || data.claimedAchievementIds == null) return false;
            for (int i = 0; i < data.claimedAchievementIds.Length; i++)
                if (data.claimedAchievementIds[i] == id) return true;
            return false;
        }

        public bool IsAchievementComplete(AchievementDef def)
        {
            if (def == null) return false;
            return GetAchievementStat(def.statKey) >= def.target;
        }

        /// True if at least one achievement is complete and not yet claimed — used to drive
        /// the HUD's "open Settings → Achievements" badge.
        public bool HasUnclaimedAchievement()
        {
            var defs = Achievements.All;
            for (int i = 0; i < defs.Length; i++)
            {
                var d = defs[i];
                if (!IsAchievementClaimed(d.id) && IsAchievementComplete(d)) return true;
            }
            return false;
        }

        public bool TryClaimAchievement(AchievementDef def)
        {
            if (def == null) return false;
            if (IsAchievementClaimed(def.id)) return false;
            if (!IsAchievementComplete(def)) return false;

            PayoutReward(def.rewardCoins, def.rewardGems, def.rewardBoosterId, def.rewardBoosterCount);

            var prev = data.claimedAchievementIds ?? new string[0];
            var next = new string[prev.Length + 1];
            System.Array.Copy(prev, next, prev.Length);
            next[prev.Length] = def.id;
            data.claimedAchievementIds = next;

            Save();
            OnAchievementClaimed?.Invoke();
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayCoin();
            return true;
        }

        // ===== Booster inventory =====

        public int GetBoosterCount(string boosterId)
        {
            if (string.IsNullOrEmpty(boosterId)) return 0;
            EnsureBoosterArrays();
            int idx = FindBoosterIndex(boosterId);
            return idx >= 0 ? data.boosterInventoryCounts[idx] : 0;
        }

        public void AddBoosters(string boosterId, int amount)
        {
            if (string.IsNullOrEmpty(boosterId) || amount <= 0) return;
            EnsureBoosterArrays();
            int idx = FindBoosterIndex(boosterId);
            if (idx < 0) idx = AddBoosterSlot(boosterId);
            data.boosterInventoryCounts[idx] += amount;
            OnBoosterInventoryChanged?.Invoke();
            Save();
        }

        /// Spend one charge of the given booster. Returns false if the player has none stored.
        public bool TryConsumeBooster(string boosterId)
        {
            if (string.IsNullOrEmpty(boosterId)) return false;
            EnsureBoosterArrays();
            int idx = FindBoosterIndex(boosterId);
            if (idx < 0 || data.boosterInventoryCounts[idx] <= 0) return false;
            data.boosterInventoryCounts[idx]--;
            OnBoosterInventoryChanged?.Invoke();
            Save();
            return true;
        }

        int FindBoosterIndex(string boosterId)
        {
            for (int i = 0; i < data.boosterInventoryIds.Length; i++)
                if (data.boosterInventoryIds[i] == boosterId) return i;
            return -1;
        }

        int AddBoosterSlot(string boosterId)
        {
            int oldLen = data.boosterInventoryIds.Length;
            var newIds = new string[oldLen + 1];
            var newCounts = new int[oldLen + 1];
            System.Array.Copy(data.boosterInventoryIds, newIds, oldLen);
            System.Array.Copy(data.boosterInventoryCounts, newCounts, oldLen);
            newIds[oldLen] = boosterId;
            newCounts[oldLen] = 0;
            data.boosterInventoryIds = newIds;
            data.boosterInventoryCounts = newCounts;
            return oldLen;
        }

        /// Grant `amount` charges of `boosterId` and fire the gift event so the HUD can toast.
        /// Routes through AddBoosters so the inventory + save flow stays consistent.
        public void GiftBooster(string boosterId, int amount)
        {
            if (string.IsNullOrEmpty(boosterId) || amount <= 0) return;
            AddBoosters(boosterId, amount);
            OnBoosterGifted?.Invoke(boosterId, amount);
        }

        /// Called once per successful level completion. Increments the lifetime counter and
        /// pays out two reward layers: the routine every-N-wins booster gift (toast in HUD)
        /// and the rare special-milestone payout (full celebration screen + bigger bundle).
        public void RegisterLevelWin()
        {
            int winsBefore = data.lifetimeLevelWins;
            data.lifetimeLevelWins = winsBefore + 1;
            int winsAfter = data.lifetimeLevelWins;

            // 1) Routine milestone every N wins → 1 charge of every booster.
            int milestoneTier = winsAfter / LevelWinMilestoneEvery;
            int lastTier = data.lastMilestoneRewardedAt / LevelWinMilestoneEvery;
            if (milestoneTier > lastTier)
            {
                data.lastMilestoneRewardedAt = milestoneTier * LevelWinMilestoneEvery;
                foreach (var def in Boosters.All) GiftBooster(def.id, 1);
            }

            // 2) Special milestone (50 / 100 / 250 / 500) — bigger reward + ceremony.
            var crossed = LevelMilestones.CrossedBetween(winsBefore, winsAfter);
            if (crossed != null)
            {
                if (crossed.rewardCoins > 0)
                {
                    data.coins += crossed.rewardCoins;
                    OnCoinsChanged?.Invoke(data.coins);
                }
                if (crossed.rewardGems > 0)
                {
                    data.gems += crossed.rewardGems;
                    OnGemsChanged?.Invoke(data.gems);
                }
                if (crossed.boosterChargesEach > 0)
                {
                    foreach (var def in Boosters.All)
                        AddBoosters(def.id, crossed.boosterChargesEach);
                }
                // Fire the event LAST so the panel can read the credited balances.
                OnLevelMilestoneReached?.Invoke(crossed);
            }

            Save();
        }

        void EnsureBoosterArrays()
        {
            if (data.boosterInventoryIds == null) data.boosterInventoryIds = new string[0];
            if (data.boosterInventoryCounts == null) data.boosterInventoryCounts = new int[data.boosterInventoryIds.Length];
            if (data.boosterInventoryCounts.Length != data.boosterInventoryIds.Length)
            {
                var resized = new int[data.boosterInventoryIds.Length];
                int copy = Mathf.Min(data.boosterInventoryCounts.Length, resized.Length);
                for (int i = 0; i < copy; i++) resized[i] = data.boosterInventoryCounts[i];
                data.boosterInventoryCounts = resized;
            }
        }

        public DailyReward ClaimDailyReward()
        {
            if (!IsDailyRewardAvailable()) return null;

            int day = GetPendingStreakDay();
            var reward = DailyRewards.For(day);

            if (reward.coins > 0)
            {
                data.coins += reward.coins;
                OnCoinsChanged?.Invoke(data.coins);
            }
            if (reward.gems > 0)
            {
                data.gems += reward.gems;
                OnGemsChanged?.Invoke(data.gems);
            }
            if (reward.fullLifeRefill)
            {
                GrantFullLives(); // also fires OnLivesChanged + Save
            }
            else if (reward.lives > 0)
            {
                for (int i = 0; i < reward.lives; i++) GrantLife();
            }

            data.dailyStreakDay = day;
            data.lastDailyClaimUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
            data.dailyClaimsTotal++;

            OnDailyClaimed?.Invoke(reward);
            Save();
            return reward;
        }

        public bool TryUpgradeHouse()
        {
            var next = HouseEvolution.GetNext(data.houseStage);
            if (next == null) return false;
            if (!SpendCoins(next.upgradeCost)) return false;
            data.houseStage += 1;
            OnHouseStageChanged?.Invoke(data.houseStage);
            Save();
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayCoin();
            return true;
        }

        public void MarkTutorialShown()
        {
            if (data.tutorialShown) return;
            data.tutorialShown = true;
            Save();
        }

        public void RecordSessionScore(int score)
        {
            if (score > data.bestSessionScore)
            {
                data.bestSessionScore = score;
                Save();
            }
        }

        public int CompleteChallengeLevel(int levelNumber, int coinRewardPerStar, int stars)
        {
            int safeLevel = Mathf.Clamp(levelNumber, 1, MergEraLevelCatalog.MaxLevel);
            EnsureChallengeProgress();
            int nextLevel = Mathf.Min(safeLevel + 1, MergEraLevelCatalog.MaxLevel);
            data.highestChallengeLevel = Mathf.Max(data.highestChallengeLevel, nextLevel);

            int previousStars = GetChallengeStars(safeLevel);
            int newStars = Mathf.Clamp(stars, 1, 3);
            int improvedStars = Mathf.Max(0, newStars - previousStars);
            if (newStars > previousStars) data.challengeStars[safeLevel - 1] = newStars;

            if (data.currentChallengeLevel <= safeLevel)
            {
                data.currentChallengeLevel = nextLevel;
                OnChallengeLevelChanged?.Invoke(data.currentChallengeLevel);
            }

            int grantedCoins = coinRewardPerStar * improvedStars;
            if (grantedCoins > 0)
            {
                data.coins += grantedCoins;
                OnCoinsChanged?.Invoke(data.coins);
            }

            Save();
            return grantedCoins;
        }

        /// Mark the given era as unlocked. Returns true the FIRST time this era is reached,
        /// false on subsequent calls — used by the era transition banner to fire only once.
        public bool TryMarkEraReached(int eraIndex)
        {
            if (eraIndex <= data.highestEraReached) return false;
            data.highestEraReached = eraIndex;
            OnNewEraReached?.Invoke(eraIndex);
            Save();
            return true;
        }

        public bool IsChallengeUnlocked(int levelNumber)
        {
            EnsureChallengeProgress();
            return Mathf.Clamp(levelNumber, 1, MergEraLevelCatalog.MaxLevel) <= data.highestChallengeLevel;
        }

        public int GetChallengeStars(int levelNumber)
        {
            EnsureChallengeProgress();
            int index = Mathf.Clamp(levelNumber, 1, MergEraLevelCatalog.MaxLevel) - 1;
            return data.challengeStars[index];
        }

        static int CoinsForLevelUp(int newLevel) => 50 * newLevel;

        void Load()
        {
            string json = PlayerPrefs.GetString(PrefsKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { data = JsonUtility.FromJson<Data>(json) ?? new Data(); }
                catch { data = new Data(); }
            }
            if (data == null) data = new Data();
            if (data.level < 1) data.level = 1;
            if (data.currentChallengeLevel < 1) data.currentChallengeLevel = 1;
            if (data.highestChallengeLevel < 1) data.highestChallengeLevel = data.currentChallengeLevel;
            data.currentChallengeLevel = Mathf.Clamp(data.currentChallengeLevel, 1, MergEraLevelCatalog.MaxLevel);
            data.highestChallengeLevel = Mathf.Clamp(Mathf.Max(data.highestChallengeLevel, data.currentChallengeLevel), 1, MergEraLevelCatalog.MaxLevel);
            EnsureChallengeProgress();

            // Migration: pre-set highestEraReached for existing saves so the celebration
            // banner doesn't pop for eras the player already played before this feature
            // existed. New profiles keep -1 so they get the Prehistory banner on the first
            // completed level (the proper "welcome" moment).
            if (data.highestEraReached < 0 && data.currentChallengeLevel > 1)
            {
                data.highestEraReached = MergEraLevelCatalog.EraIndexForLevel(data.currentChallengeLevel);
            }
        }

        void EnsureChallengeProgress()
        {
            int count = MergEraLevelCatalog.MaxLevel;
            if (data.challengeStars == null || data.challengeStars.Length != count)
            {
                var resized = new int[count];
                if (data.challengeStars != null)
                {
                    int copy = Mathf.Min(data.challengeStars.Length, resized.Length);
                    for (int i = 0; i < copy; i++) resized[i] = Mathf.Clamp(data.challengeStars[i], 0, 3);
                }
                data.challengeStars = resized;
            }

            if (data.currentChallengeLevel < 1) data.currentChallengeLevel = 1;
            if (data.highestChallengeLevel < 1) data.highestChallengeLevel = 1;
            data.currentChallengeLevel = Mathf.Clamp(data.currentChallengeLevel, 1, count);
            data.highestChallengeLevel = Mathf.Clamp(data.highestChallengeLevel, 1, count);
        }

        public void Save()
        {
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public void SetLanguage(string code)
        {
            if (string.IsNullOrEmpty(code) || data.language == code) return;
            data.language = code;
            Save();
            MergEraLocale.SetLanguage(code);
        }

        public void ResetProfile()
        {
            data = new Data();
            EnsureChallengeProgress();
            EnsureLivesData();
            Save();
            OnXpChanged?.Invoke(0);
            OnCoinsChanged?.Invoke(0);
            OnGemsChanged?.Invoke(data.gems);
            OnChallengeLevelChanged?.Invoke(data.currentChallengeLevel);
            OnLivesChanged?.Invoke(data.lives);
        }

        // ===== Backup / restore =====

        /// Serialize the profile to a JSON string so the player can copy it to the clipboard
        /// (or paste it on another device) as a backup.
        public string ExportToJson()
        {
            return JsonUtility.ToJson(data, prettyPrint: true);
        }

        /// Replace the current profile with the given JSON. Returns false (and changes
        /// nothing) if the JSON is invalid. On success the on-change events fire so every
        /// panel re-reads the new state.
        public bool TryImportFromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return false;
            Data parsed;
            try { parsed = JsonUtility.FromJson<Data>(json); }
            catch { return false; }
            if (parsed == null) return false;

            data = parsed;
            EnsureChallengeProgress();
            EnsureLivesData();
            EnsureQuestArrays();
            EnsureBoosterArrays();
            Save();

            // Republish everything so every panel pulls in the restored state.
            OnXpChanged?.Invoke(data.xpIntoLevel);
            OnCoinsChanged?.Invoke(data.coins);
            OnGemsChanged?.Invoke(data.gems);
            OnLivesChanged?.Invoke(data.lives);
            OnChallengeLevelChanged?.Invoke(data.currentChallengeLevel);
            OnHouseStageChanged?.Invoke(data.houseStage);
            OnDailyQuestsChanged?.Invoke();
            OnBoosterInventoryChanged?.Invoke();
            return true;
        }
    }
}
