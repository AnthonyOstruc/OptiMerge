using System.Collections.Generic;
using UnityEngine;

namespace MergEra
{
    /// Falling = classic spawner drops a controllable piece each turn.
    /// Puzzle  = the board starts pre-filled from `prefilledTiers`; the spawner is still
    ///           active so the player can drop new pieces to trigger chain reactions on the
    ///           pre-placed setup. Designed for "set-piece" levels (Candy-Crush feel).
    public enum LevelMode
    {
        Falling = 0,
        Puzzle  = 1,
    }

    [System.Serializable]
    public class MergEraLevelDefinition
    {
        public int levelNumber;
        public string title;
        public int moveLimit;
        public int targetTileLevel;
        public int targetTileCount;
        public int targetScore;
        public int targetMerges;
        public int targetCombo;
        /// Number of blocker tiles the player must clear to win. 0 = no blocker goal.
        /// Blockers are placed via negative values in `prefilledTiers` (-1 = blocker).
        public int targetBlockerClears;
        public int twoStarScore;
        public int threeStarScore;
        public int coinReward;

        // ===== Mode =====
        public LevelMode mode = LevelMode.Falling;
        /// Row-major grid of starting tiers for Puzzle levels. row 0 = BOTTOM row.
        /// 0 = empty cell. Tier values are 1-based (1 = first MergeChain entry).
        /// Rows may have fewer entries than the column count — missing entries are empty.
        public int[][] prefilledTiers;
        /// Puzzle-mode: spawn a fresh tile at the top of the board after each merge so the
        /// player always has material to work with (Candy-Crush "no dead space" feel).
        /// Set false on levels designed as one-shot puzzles with exact material.
        public bool puzzleAutoRefill = true;
        /// Tier used for auto-refilled tiles. 0 = auto (defaults to targetTileLevel - 2,
        /// clamped to 1+). Set explicitly to lock the refill chain at a specific tier.
        public int puzzleRefillTier;

        // ===== Modifiers =====
        // 0 means "use the chain's default". Positive value overrides the highest tier
        // the spawner can roll for the active falling piece.
        public int maxSpawnTier;
        // Disable the up-swipe Chaos Swap modal for this level.
        public bool disableChaosSwap;
        // Disable double-tap Destroy for this level.
        public bool disableDestroy;
        // Multiplier on the falling-piece gravity. >1 = faster fall = more pressure.
        public float fallSpeedMultiplier = 1f;

        public bool IsPuzzle => mode == LevelMode.Puzzle && prefilledTiers != null && prefilledTiers.Length > 0;

        /// The tier value the spawner should use to refill the board after each merge in
        /// puzzle mode. Falls back to two tiers below the goal so the player keeps having
        /// chainable material to work with.
        public int EffectiveRefillTier
        {
            get
            {
                if (puzzleRefillTier > 0) return puzzleRefillTier;
                if (HasTileGoal) return Mathf.Max(1, targetTileLevel - 2);
                return 2;
            }
        }
        public bool HasTileGoal => targetTileLevel > 0 && targetTileCount > 0;
        public bool HasScoreGoal => targetScore > 0;
        public bool HasMergeGoal => targetMerges > 0;
        public bool HasComboGoal => targetCombo > 1;
        public bool HasBlockerGoal => targetBlockerClears > 0;
        public bool HasAnyModifier =>
            maxSpawnTier > 0 || disableChaosSwap || disableDestroy || fallSpeedMultiplier > 1.05f;

        public string ShortGoalText()
        {
            if (HasBlockerGoal) return $"Free {targetBlockerClears} frozen tile{(targetBlockerClears == 1 ? "" : "s")}";
            if (HasTileGoal)
                return $"Make {MergEraStyle.MergeObjectNameForLevel(targetTileLevel)} x{targetTileCount}";
            if (HasComboGoal) return $"Reach combo x{targetCombo}";
            if (HasMergeGoal) return $"Make {targetMerges} merges";
            if (HasScoreGoal) return $"Score {targetScore:N0}";
            return "Clear the board";
        }

        public int StarsForResult(int score, int movesRemaining)
        {
            int stars = 1;
            int twoStarMoveBonus = Mathf.Max(2, moveLimit / 6);
            int threeStarMoveBonus = Mathf.Max(4, moveLimit / 4);

            if (score >= twoStarScore || movesRemaining >= twoStarMoveBonus) stars = 2;
            if (score >= threeStarScore || movesRemaining >= threeStarMoveBonus) stars = 3;
            return Mathf.Clamp(stars, 1, 3);
        }
    }

    /// 100 levels generated from a small set of templates with escalating difficulty,
    /// era theming, and "boss" levels every 10 levels. Hand-tuned intro for levels 1-8
    /// to ensure the early experience is friendly; procedural beyond that.
    public static class MergEraLevelCatalog
    {
        // NOTE: These title pools must be declared BEFORE `Levels`, because static field
        // initializers run in textual order. `BuildLevels()` (which initializes Levels)
        // calls `TitleForLevel` which reads from these arrays — if they're declared after
        // Levels, they're still null at that point and the catalog throws a TypeInitializer
        // exception on first access.

        // Static title pools per era. Generated levels cycle through the era's titles so
        // every level has a flavorful name without needing 100 hand-picked strings.
        static readonly string[][] LevelTitles =
        {
            // Dragon Hatchery
            new[] { "Egg Chamber", "Cracked Shell", "First Hatchling", "Ember Nest", "Young Drake", "Cave Imp", "Forest Whelp", "Horned Whelp", "Scale Cache", "Nest Guardian" },
            // Wyvern Ruins
            new[] { "Broken Arch", "Claw Shrine", "Wyvern Perch", "Basilisk Trail", "Griffin Watch", "Manticore Den", "Chimera Gate", "Ruined Spire", "Ancient Talon", "Sky Hunt" },
            // Frost Beast Peaks
            new[] { "Frost Egg", "Ice Whelp", "Frozen Ridge", "Behemoth Path", "Crystal Nest", "Ice Dragon", "Storm Roc", "Glacier Maw", "Whiteout Chase", "Peak Sentinel" },
            // Hydra Swamp
            new[] { "Swamp Scale", "Bog Serpent", "Hydra Head", "Three-Neck Mire", "Shadow Bog", "Bone Drift", "Toxic Lanterns", "Blackwater Bend", "Sunken Bones", "Marsh Ambush" },
            // Elder Dragon Citadel
            new[] { "Elder Scale", "Ancient Wing", "Dragon Lord", "Celestial Gate", "Eternal Flame", "Obsidian Hall", "Gold Hoard", "Arcane Roost", "Titan Skull", "Final Citadel" },
        };

        static readonly string[] BossTitles =
        {
            "Hatchery Alpha",
            "Ancient Wyvern",
            "Frost Dragon",
            "Shadow Hydra",
            "Eternal Dragon",
        };

        static readonly MergEraLevelDefinition[] Levels = BuildLevels();

        public static int MaxLevel => Levels.Length;

        public static MergEraLevelDefinition Get(int levelNumber)
        {
            int index = Mathf.Clamp(levelNumber, 1, MaxLevel) - 1;
            return Levels[index];
        }

        // ===== Generation =====

        const int TotalLevels = 100;

        static MergEraLevelDefinition[] BuildLevels()
        {
            var list = new List<MergEraLevelDefinition>(TotalLevels);

            // Hand-tuned introduction (levels 1-8). These ramp the player from first eggs
            // to early drakes without overwhelming them.
            list.Add(new MergEraLevelDefinition { levelNumber = 1, title = "First Hatch",    moveLimit = 14, targetTileLevel = 3, targetTileCount = 1, targetScore = 40,   targetMerges = 2, twoStarScore = 80,   threeStarScore = 130,  coinReward = 80 });
            list.Add(new MergEraLevelDefinition { levelNumber = 2, title = "Twin Eggs",      moveLimit = 16, targetTileLevel = 3, targetTileCount = 2, targetScore = 90,   targetMerges = 4, twoStarScore = 160,  threeStarScore = 240,  coinReward = 110 });
            list.Add(new MergEraLevelDefinition { levelNumber = 3, title = "Ember Hatchling", moveLimit = 18, targetTileLevel = 4, targetTileCount = 1, targetScore = 150,  targetMerges = 5, twoStarScore = 260,  threeStarScore = 390,  coinReward = 140 });
            list.Add(new MergEraLevelDefinition { levelNumber = 4, title = "Combo Hunt",     moveLimit = 20, targetTileLevel = 4, targetTileCount = 1, targetScore = 220,                    targetCombo = 2, twoStarScore = 360,  threeStarScore = 520,  coinReward = 170 });
            list.Add(new MergEraLevelDefinition { levelNumber = 5, title = "Young Drake",    moveLimit = 22, targetTileLevel = 5, targetTileCount = 1, targetScore = 320,  targetMerges = 8, twoStarScore = 520,  threeStarScore = 760,  coinReward = 220 });
            // Level 6 — PUZZLE intro. Pure tap-to-merge, fully tiled board (no gaps). After
            // each merge the spawner drops a fresh tier-3 from above so the player keeps
            // having material to chain — Candy-Crush "endless cascade" feel.
            list.Add(new MergEraLevelDefinition
            {
                levelNumber = 6, title = "Nest Control", moveLimit = 8,
                targetTileLevel = 5, targetTileCount = 2,
                twoStarScore = 1, threeStarScore = 1, coinReward = 280,
                mode = LevelMode.Puzzle,
                puzzleRefillTier = 3,
                prefilledTiers = new int[][]
                {
                    new int[] { 4, 4, 3, 4, 4 }, // row 0 — pairs of tier-4 + a tier-3 anchor
                    new int[] { 3, 3, 3, 3, 3 }, // row 1 — full row of tier-3 for chain fuel
                },
            });
            list.Add(new MergEraLevelDefinition { levelNumber = 7, title = "Cave Imp",       moveLimit = 26, targetTileLevel = 6, targetTileCount = 1, targetScore = 760,  targetMerges = 12, twoStarScore = 1150, threeStarScore = 1550, coinReward = 350 });
            // Level 8 — PUZZLE chain. Fully tiled multi-row layout. Cascading merges drop
            // toward tier-6. Refills with tier-4 so the player gets useful chain material.
            list.Add(new MergEraLevelDefinition
            {
                levelNumber = 8, title = "Clean Chain", moveLimit = 12,
                targetTileLevel = 6, targetTileCount = 2,
                twoStarScore = 1, threeStarScore = 1, coinReward = 450,
                mode = LevelMode.Puzzle,
                puzzleRefillTier = 4,
                prefilledTiers = new int[][]
                {
                    new int[] { 4, 5, 4, 5, 4 }, // row 0 — alternating tier-4 / tier-5
                    new int[] { 5, 4, 5, 4, 5 }, // row 1 — staggered so vertical pairs exist
                    new int[] { 4, 4, 5, 4, 4 }, // row 2 — twin tier-4 pairs around a tier-5
                },
            });

            // Level 9 — BLOCKER tutorial. Fully tiled (no gaps). Blockers are wedged into
            // a tier-3 grid; merging any adjacent tier-3 pair shatters the blockers in
            // range. Refills keep the chain reaction alive.
            list.Add(new MergEraLevelDefinition
            {
                levelNumber = 9, title = "Frozen Trial", moveLimit = 12,
                targetBlockerClears = 4,
                twoStarScore = 1, threeStarScore = 1, coinReward = 400,
                mode = LevelMode.Puzzle,
                puzzleRefillTier = 3,
                prefilledTiers = new int[][]
                {
                    new int[] {  3,  3, -1,  3,  3 }, // row 0 — pair | blocker | pair
                    new int[] {  3, -1,  3, -1,  3 }, // row 1 — blockers in cracks
                    new int[] {  3,  3, -1,  3,  3 }, // row 2 — mirror of row 0
                },
            });

            // Procedural body: levels 10-100.
            for (int n = 10; n <= TotalLevels; n++)
                list.Add(GenerateLevel(n));

            return list.ToArray();
        }

        static MergEraLevelDefinition GenerateLevel(int n)
        {
            bool isBoss = n % 10 == 0;
            int eraIndex = EraIndexForLevel(n);                 // 0..4
            int targetTier = TargetTierForLevel(n);             // climbs gently
            int targetCount = TargetCountForLevel(n, isBoss);
            int moves = MovesForLevel(n, isBoss);
            int comboGoal = ComboGoalForLevel(n);
            int mergeGoal = MergeGoalForLevel(n);
            int scoreFloor = ScoreFloorForLevel(n);

            // Rotate goal flavor every level so the player never sees the same goal type two
            // levels in a row. Boss levels stack tile + score goals for extra spice.
            int flavor = (n - 1) % 4;
            int finalCombo = 0;
            int finalMerges = 0;
            int finalTileLevel = targetTier;
            int finalTileCount = targetCount;

            if (!isBoss)
            {
                switch (flavor)
                {
                    case 0: // pure tile goal
                        finalMerges = 0;
                        finalCombo = 0;
                        break;
                    case 1: // tile + merge count
                        finalMerges = mergeGoal;
                        finalCombo = 0;
                        break;
                    case 2: // tile + combo
                        finalMerges = 0;
                        finalCombo = comboGoal;
                        break;
                    case 3: // merge count primary (smaller tile goal)
                        finalTileLevel = Mathf.Max(3, targetTier - 1);
                        finalTileCount = Mathf.Max(1, targetCount - 1);
                        finalMerges = mergeGoal + 4;
                        finalCombo = 0;
                        break;
                }
            }
            else
            {
                // Boss: bigger tile target + score target combo
                finalMerges = 0;
                finalCombo = Mathf.Max(2, comboGoal);
            }

            int twoStar = Mathf.RoundToInt(scoreFloor * 1.6f);
            int threeStar = Mathf.RoundToInt(scoreFloor * 2.4f);
            int coinReward = CoinRewardForLevel(n, isBoss);
            string title = TitleForLevel(n, eraIndex, isBoss);

            // Every 7th non-boss level is a PUZZLE: pre-filled board + lower spawn cap so the
            // player gets predictable drops to chain into the pre-placed setup. Cadence is
            // deliberately not 5/10 — both clash with boss positions and feel mechanical.
            bool isPuzzle = !isBoss && n % 7 == 0;
            LevelMode mode = isPuzzle ? LevelMode.Puzzle : LevelMode.Falling;
            int[][] layout = isPuzzle ? GeneratePuzzleLayout(n, finalTileLevel) : null;
            int puzzleSpawnCap = isPuzzle ? Mathf.Max(1, finalTileLevel - 2) : 0;
            int generatedSpawnCap = MaxSpawnTierForLevel(n);

            return new MergEraLevelDefinition
            {
                levelNumber = n,
                title = title,
                moveLimit = moves,
                targetTileLevel = finalTileLevel,
                targetTileCount = finalTileCount,
                targetScore = scoreFloor,
                targetMerges = finalMerges,
                targetCombo = finalCombo,
                twoStarScore = twoStar,
                threeStarScore = threeStar,
                coinReward = coinReward,
                mode = mode,
                prefilledTiers = layout,
                // For puzzle levels we tighten the spawn cap below the goal tier so the player
                // gets useful drops; otherwise use the standard per-level cap.
                maxSpawnTier = isPuzzle ? puzzleSpawnCap : generatedSpawnCap,
                disableChaosSwap = ChaosSwapDisabledForLevel(n, isBoss),
                disableDestroy = DestroyDisabledForLevel(n, isBoss),
                fallSpeedMultiplier = FallSpeedMultiplierForLevel(n, isBoss),
            };
        }

        /// Deterministic puzzle layout for procedural levels. Boards are FULLY TILED (no
        /// gaps) — the merge spawner replenishes each merge with a fresh tile so the player
        /// never sees dead space. Mix of `prevTier` (= goal-1) and `baseTier` (= goal-2)
        /// across three rotating patterns for variety.
        static int[][] GeneratePuzzleLayout(int n, int seedTier)
        {
            int prevTier = Mathf.Max(2, seedTier - 1);
            int baseTier = Mathf.Max(1, seedTier - 2);

            switch (n % 3)
            {
                case 0:
                    // Twin pairs + base floor.
                    return new int[][]
                    {
                        new int[] { prevTier, prevTier, baseTier, prevTier, prevTier },
                        new int[] { baseTier, baseTier, baseTier, baseTier, baseTier },
                    };
                case 1:
                    // Chequered cascade.
                    return new int[][]
                    {
                        new int[] { baseTier, prevTier, baseTier, prevTier, baseTier },
                        new int[] { prevTier, baseTier, prevTier, baseTier, prevTier },
                        new int[] { baseTier, baseTier, baseTier, baseTier, baseTier },
                    };
                default:
                    // Crown + dense floor.
                    return new int[][]
                    {
                        new int[] { baseTier, baseTier, baseTier, baseTier, baseTier },
                        new int[] { baseTier, prevTier, prevTier, prevTier, baseTier },
                        new int[] { baseTier, baseTier, baseTier, baseTier, baseTier },
                    };
            }
        }

        // ===== Modifier rules =====
        // Keep early levels deliberately limited so the player has to merge from the ground up,
        // then loosen the constraints as they learn the rope. Bosses dial up the pressure.

        static int MaxSpawnTierForLevel(int n)
        {
            if (n <= 5) return 1;   // only Dragon Egg - pure intro
            if (n <= 12) return 2;  // up to Cracked Egg
            if (n <= 25) return 3;  // up to Hatchling
            if (n <= 45) return 4;  // up to Ember Hatchling
            if (n <= 75) return 5;
            return 6;
        }

        static bool ChaosSwapDisabledForLevel(int n, bool isBoss)
        {
            if (n < 6) return false;                 // available from level 6 onward
            // Every 7th non-boss level removes the safety net to force planning.
            return !isBoss && (n % 7 == 0);
        }

        static bool DestroyDisabledForLevel(int n, bool isBoss)
        {
            if (n < 10) return false;
            // Every 11th level removes destroy → can't dig yourself out.
            return !isBoss && (n % 11 == 0);
        }

        static float FallSpeedMultiplierForLevel(int n, bool isBoss)
        {
            if (isBoss) return 1.20f;                // bosses stay tense without becoming unreadable
            if (n < 20) return 1f;
            if (n % 5 == 0) return 1.22f;            // every 5th level: time-pressure variant
            return 1f;
        }

        // ----- Era metadata (public so other systems can match the level map's eras) -----

        public const int EraCount = 5;
        public const int LevelsPerEra = 20;

        // Era names and descriptions resolve through MergEraLocale so they follow the player's
        // chosen language. The indexer-style API is kept (EraNames[i]) but each access re-resolves
        // — cheap dictionary lookup, and means a language change is visible without rebuilding.
        public static string[] EraNames => new[]
        {
            MergEraLocale.Get("era.0_name"),
            MergEraLocale.Get("era.1_name"),
            MergEraLocale.Get("era.2_name"),
            MergEraLocale.Get("era.3_name"),
            MergEraLocale.Get("era.4_name"),
        };

        public static string[] EraDescriptions => new[]
        {
            MergEraLocale.Get("era.0_desc"),
            MergEraLocale.Get("era.1_desc"),
            MergEraLocale.Get("era.2_desc"),
            MergEraLocale.Get("era.3_desc"),
            MergEraLocale.Get("era.4_desc"),
        };

        public static int EraIndexForLevel(int n)
        {
            if (n <= 20) return 0; // Dragon Hatchery
            if (n <= 40) return 1; // Wyvern Ruins
            if (n <= 60) return 2; // Frost Beast Peaks
            if (n <= 80) return 3; // Hydra Swamp
            return 4;              // Elder Dragon Citadel
        }

        public static string EraNameForLevel(int n) => MergEraLocale.Get($"era.{Mathf.Clamp(EraIndexForLevel(n), 0, EraCount - 1)}_name");
        public static string EraDescriptionForLevel(int n) => MergEraLocale.Get($"era.{Mathf.Clamp(EraIndexForLevel(n), 0, EraCount - 1)}_desc");

        /// Target tier slowly climbs from 3 (early hatchery) to 13 (late elder citadel).
        /// Aggressive caps keep target tiles attainable within the move budget.
        static int TargetTierForLevel(int n)
        {
            if (n <= 8) return Mathf.Clamp(3 + n / 3, 3, 6);
            // Linear ramp from tier 5 at level 9 to tier 13 at level 100.
            float t = Mathf.InverseLerp(9f, 100f, n);
            int tier = Mathf.RoundToInt(Mathf.Lerp(5f, 13f, t));
            return Mathf.Clamp(tier, 3, 13);
        }

        /// Boss levels demand 2-3 of the target tile, others demand 1-2 depending on level.
        static int TargetCountForLevel(int n, bool isBoss)
        {
            if (isBoss) return n < 30 ? 2 : 3;
            if (n < 20) return 1;
            if (n < 50) return Random01(n) < 0.5f ? 1 : 2;
            return 2;
        }

        static int MovesForLevel(int n, bool isBoss)
        {
            int baseMoves = 18 + Mathf.Min(n / 3, 18); // up to 36 at level 54+
            if (isBoss) baseMoves += 6;                 // boss = extra breathing room
            return baseMoves;
        }

        static int ComboGoalForLevel(int n)
        {
            if (n < 15) return 2;
            if (n < 35) return 3;
            if (n < 60) return 4;
            return 5;
        }

        static int MergeGoalForLevel(int n)
        {
            // Scales with move limit so the goal is achievable.
            int moves = MovesForLevel(n, false);
            return Mathf.RoundToInt(moves * 0.45f + n * 0.10f);
        }

        static int ScoreFloorForLevel(int n)
        {
            // Approximate baseline: tier-based score scales roughly with target value.
            int tier = TargetTierForLevel(n);
            int tileValue = MergEraScoreValueForTier(tier);
            int count = Mathf.Max(1, TargetCountForLevel(n, false));
            return tileValue * count + n * 25;
        }

        static int MergEraScoreValueForTier(int tier)
        {
            // Mirrors the merge XP rewards scaling: roughly 10 / 25 / 50 / 100 / 200 banding.
            if (tier <= 4) return 30;
            if (tier <= 7) return 90;
            if (tier <= 10) return 220;
            if (tier <= 12) return 460;
            return 800;
        }

        static int CoinRewardForLevel(int n, bool isBoss)
        {
            int baseCoins = 80 + n * 22;
            if (isBoss) baseCoins = Mathf.RoundToInt(baseCoins * 1.6f);
            return baseCoins;
        }

        // ----- Titles -----

        static string TitleForLevel(int n, int era, bool isBoss)
        {
            if (isBoss) return BossTitles[era];
            int slot = (n - 9) % LevelTitles[era].Length;
            return LevelTitles[era][slot];
        }

        /// Stable pseudo-random per level number — picks vary deterministically.
        static float Random01(int seed)
        {
            unchecked
            {
                int s = seed * 73856093 ^ (seed + 12345) * 19349663;
                s = s & 0x7FFFFFFF;
                return (s % 10000) / 10000f;
            }
        }
    }
}
