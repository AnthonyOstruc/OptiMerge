using UnityEngine;

namespace MergEra
{
    public class MergeGameManager : MonoBehaviour
    {
        [Header("References")]
        public MergeChain chain;
        public MergeSpawner spawner;
        public PlayfieldSetup playfield;
        public TouchInputController input;

        [Header("Chaos Swap probabilities")]
        [Range(0f, 1f)] public float chaosUpgradeChance = 0.40f;
        [Range(0f, 1f)] public float chaosDowngradeChance = 0.40f;
        // remainder → penalty object

        [Header("Game Over")]
        [Tooltip("If a placed object's top crosses this world Y for longer than the grace, the game ends. The active spawn piece is ignored.")]
        public float gameOverLineY = 4.0f;
        public float gameOverGrace = 0.35f;

        [Header("Combo")]
        [Tooltip("Max time (s) between two merges to count as a chain. Successive merges add bonus XP.")]
        public float comboWindow = 0.7f;
        [Tooltip("Bonus XP awarded per extra merge in a chain (combo length - 1).")]
        public int comboBonusXp = 100;

        [Header("State")]
        public int score;
        public Era highestEra = Era.Prehistory;

        public MergeObject ActiveObject => spawner != null ? spawner.Active : null;
        public bool IsGameOver => gameOver;
        public int CoinsEarnedThisSession => PlayerProfile.Instance != null
            ? Mathf.Max(0, PlayerProfile.Instance.data.coins - coinsAtSessionStart)
            : 0;
        public bool IsLevelComplete => levelComplete;
        public int CurrentChallengeLevel => currentChallengeLevel;
        public MergEraLevelDefinition CurrentChallenge => MergEraLevelCatalog.Get(currentChallengeLevel);
        public int MovesUsed => movesUsed;
        public int MovesRemaining => Mathf.Max(0, (CurrentChallenge != null ? CurrentChallenge.moveLimit : 0) + boosterExtraMoves - movesUsed);

        // Per-challenge booster amounts, set in StartChallenge and applied during RestartGame.
        int boosterExtraMoves;
        int boosterExtraDestroys;
        int boosterSpawnTierBonus;
        public int TargetTileProgress => producedTargetTiles;
        public int MergesMade => mergesMade;
        public int BlockersCleared => blockersCleared;
        public int BestComboThisLevel => bestComboThisLevel;
        public bool IsPuzzleMode => CurrentChallenge != null && CurrentChallenge.IsPuzzle;
        public int LastCompletedStars => lastCompletedStars;
        public int LastCompletedCoinReward => lastCompletedCoinReward;

        public System.Action<int> OnScoreChanged;
        public System.Action<MergeObjectData, int> OnMerged; // data, comboLength
        public System.Action<Era> OnEraReached;
        public System.Action OnGameOver;
        public System.Action OnLevelComplete;
        public System.Action OnChallengeProgressChanged;
        public System.Action OnRestart;

        float overflowTimer;
        bool gameOver;
        bool levelComplete;
        float lastMergeTime;
        int comboLength;
        int coinsAtSessionStart;
        int currentChallengeLevel = 1;
        int movesUsed;
        int mergesMade;
        int producedTargetTiles;
        int blockersCleared;
        int bestComboThisLevel;
        int lastCompletedStars;
        int lastCompletedCoinReward;
        bool challengeCheckPending;

        void Start()
        {
            if (chain == null) chain = AutoLocateChain();
            if (playfield == null) playfield = FindAnyObjectByType<PlayfieldSetup>();
            if (spawner == null) spawner = FindAnyObjectByType<MergeSpawner>();
            if (input == null) input = FindAnyObjectByType<TouchInputController>();

            if (spawner != null)
            {
                if (spawner.chain == null) spawner.chain = chain;
                spawner.OnMergeRequested += HandleMergeRequested;
                spawner.OnSpawned += TrackSpawnedActive;
                if (spawner.Active != null) TrackSpawnedActive(spawner.Active);
            }
            if (input != null) input.game = this;

            if (PlayerProfile.Instance != null) coinsAtSessionStart = PlayerProfile.Instance.data.coins;
            currentChallengeLevel = PlayerProfile.Instance != null
                ? PlayerProfile.Instance.data.currentChallengeLevel
                : 1;
            currentChallengeLevel = Mathf.Clamp(currentChallengeLevel, 1, MergEraLevelCatalog.MaxLevel);
            if (playfield != null) playfield.SetBackgroundForLevel(currentChallengeLevel);
            ResetChallengeProgress();
        }

        void OnDestroy()
        {
            if (spawner != null)
            {
                spawner.OnMergeRequested -= HandleMergeRequested;
                spawner.OnSpawned -= TrackSpawnedActive;
            }
        }

        void Update()
        {
            if (gameOver || levelComplete) return;
            if (challengeCheckPending)
            {
                challengeCheckPending = false;
                EvaluateChallengeState();
                if (gameOver || levelComplete) return;
            }
            CheckGameOver();
        }

        void TrackSpawnedActive(MergeObject obj)
        {
            if (obj == null) return;
            obj.OnPlaced -= HandleChallengeMoveSpent;
            obj.OnPlaced += HandleChallengeMoveSpent;
        }

        void HandleChallengeMoveSpent(MergeObject obj)
        {
            if (obj != null) obj.OnPlaced -= HandleChallengeMoveSpent;
            if (gameOver || levelComplete) return;

            movesUsed++;
            challengeCheckPending = true;
            OnChallengeProgressChanged?.Invoke();
        }

        void ResetChallengeProgress()
        {
            movesUsed = 0;
            mergesMade = 0;
            producedTargetTiles = 0;
            blockersCleared = 0;
            bestComboThisLevel = 0;
            lastCompletedStars = 0;
            lastCompletedCoinReward = 0;
            challengeCheckPending = false;
            levelComplete = false;
            OnChallengeProgressChanged?.Invoke();
        }

        void EvaluateChallengeState()
        {
            if (IsChallengeComplete())
            {
                TriggerLevelComplete();
                return;
            }

            var challenge = CurrentChallenge;
            if (challenge != null && movesUsed >= challenge.moveLimit)
                TriggerGameOver();
        }

        bool IsChallengeComplete()
        {
            var challenge = CurrentChallenge;
            if (challenge == null) return false;

            if (challenge.HasTileGoal && producedTargetTiles < challenge.targetTileCount) return false;
            if (challenge.HasScoreGoal && score < challenge.targetScore) return false;
            if (challenge.HasMergeGoal && mergesMade < challenge.targetMerges) return false;
            if (challenge.HasComboGoal && bestComboThisLevel < challenge.targetCombo) return false;
            if (challenge.HasBlockerGoal && blockersCleared < challenge.targetBlockerClears) return false;
            return true;
        }

        void TriggerLevelComplete()
        {
            if (levelComplete || gameOver) return;
            levelComplete = true;
            var challenge = CurrentChallenge;
            lastCompletedStars = challenge != null ? challenge.StarsForResult(score, MovesRemaining) : 1;
            lastCompletedCoinReward = 0;
            Debug.Log($"MergEra: LEVEL {currentChallengeLevel} COMPLETE — score {score}");
            if (PlayerProfile.Instance != null)
            {
                PlayerProfile.Instance.RecordSessionScore(score);
                lastCompletedCoinReward = PlayerProfile.Instance.CompleteChallengeLevel(
                    currentChallengeLevel,
                    challenge != null ? challenge.coinReward : 0,
                    lastCompletedStars);

                // The level the player just unlocked is currentChallengeLevel + 1; if that
                // crosses into a new era, flag it so the EraTransitionPanel pops up.
                int nextLevel = Mathf.Min(currentChallengeLevel + 1, MergEraLevelCatalog.MaxLevel);
                int nextEra = MergEraLevelCatalog.EraIndexForLevel(nextLevel);
                PlayerProfile.Instance.TryMarkEraReached(nextEra);

                // Daily quest progress from finishing a level.
                PlayerProfile.Instance.IncrementQuestTracker(QuestTracker.LevelsWon, 1);
                if (lastCompletedStars >= 3)
                    PlayerProfile.Instance.IncrementQuestTracker(QuestTracker.ThreeStarWins, 1);
                if (lastCompletedCoinReward > 0)
                    PlayerProfile.Instance.IncrementQuestTracker(QuestTracker.CoinsEarned, lastCompletedCoinReward);

                // Lifetime stat + every-Nth-win milestone reward (one booster of each type).
                PlayerProfile.Instance.RegisterLevelWin();
            }
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayLevelUp();
            OnChallengeProgressChanged?.Invoke();
            OnLevelComplete?.Invoke();
        }

        void CheckGameOver()
        {
            // Look for any placed object whose top exceeds the line.
            bool over = false;
            var all = FindObjectsByType<MergeObject>();
            for (int i = 0; i < all.Length; i++)
            {
                var o = all[i];
                if (o == null || !o.IsPlaced) continue;
                if (o.Data == null) continue;
                float top = o.transform.position.y + o.GameplayRadius;
                if (top > gameOverLineY) { over = true; break; }
            }

            if (over) overflowTimer += Time.deltaTime;
            else overflowTimer = 0f;

            if (overflowTimer >= gameOverGrace) TriggerGameOver();
        }

        void TriggerGameOver()
        {
            gameOver = true;
            Debug.Log($"MergEra: GAME OVER — score {score}");
            if (PlayerProfile.Instance != null) PlayerProfile.Instance.RecordSessionScore(score);
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayGameOver();
            OnGameOver?.Invoke();
        }

        void HandleMergeRequested(MergeObject a, MergeObject b)
        {
            if (a == null || b == null) return;
            int nextLevel = a.Level + 1;
            Vector3 midpoint = (a.transform.position + b.transform.position) * 0.5f;

            var nextData = chain != null ? chain.Get(nextLevel) : null;
            Destroy(a.gameObject);
            Destroy(b.gameObject);

            // Combo bookkeeping: a merge within the window extends the chain, otherwise it resets.
            if (Time.time - lastMergeTime <= comboWindow) comboLength++;
            else comboLength = 1;
            lastMergeTime = Time.time;

            if (nextData == null)
            {
                mergesMade++;
                bestComboThisLevel = Mathf.Max(bestComboThisLevel, comboLength);
                challengeCheckPending = true;
                AddScore(1000);
                AwardXp(1000, comboLength);
                OnChallengeProgressChanged?.Invoke();
                Debug.Log("MergEra: max tier merge — fireworks!");
                return;
            }

            var spawned = spawner.Create(nextData, midpoint, controllable: false);
            spawned.PlayPopAnimation();

            int baseXp = nextData.xpReward;
            int comboBonus = (comboLength - 1) * comboBonusXp;
            int totalXp = baseXp + comboBonus;

            mergesMade++;
            bestComboThisLevel = Mathf.Max(bestComboThisLevel, comboLength);
            var challenge = CurrentChallenge;
            if (challenge != null && challenge.HasTileGoal && nextLevel >= challenge.targetTileLevel)
                producedTargetTiles++;
            challengeCheckPending = true;

            // Any blocker within ~1 tile of the merge midpoint shatters. This is what makes
            // the "blocker" goal meaningful: the player must engineer merges next to frozen
            // tiles to free them, rather than just chaining anywhere on the board.
            ClearBlockersNear(midpoint);

            // Puzzle mode: replenish the board so the player never runs out of pieces
            // mid-level. Drops one fresh tile from above per merge (Candy Crush feel).
            ReplenishPuzzleBoard();

            AddScore(totalXp);
            AwardXp(totalXp, comboLength);
            OnChallengeProgressChanged?.Invoke();
            OnMerged?.Invoke(nextData, comboLength);

            int particleCount = 14 + nextLevel * 2 + (comboLength - 1) * 6;
            MergeFx.Burst(midpoint, MergEraStyle.TileFace(nextData), particleCount,
                speed: 5f + nextLevel * 0.3f, lifetime: 0.55f);

            if (CameraShake.Instance != null)
            {
                float magnitude = 0.05f + Mathf.Min(nextLevel, 12) * 0.012f + (comboLength - 1) * 0.04f;
                float duration = 0.1f + Mathf.Min(nextLevel, 10) * 0.015f;
                CameraShake.Instance.Shake(magnitude, duration);
            }

            // Combo callout and screen flash. Chains of 2+ pop a world-space "x2!" floater
            // at the merge midpoint; 4+ adds a quick coloured full-screen flash so big chains
            // feel earned.
            if (comboLength >= 2)
            {
                ComboFloater.Spawn(midpoint, comboLength);
            }
            if (comboLength >= 4)
            {
                Color flashColor = comboLength >= 5
                    ? new Color(1f, 0.30f, 0.65f)   // hot pink for legendary chains
                    : new Color(1f, 0.55f, 0.20f);  // orange for big chains
                ScreenFlash.Get().Flash(flashColor, intensity: 0.40f, duration: 0.32f);
            }

            // Daily quest tracking — every merge advances the merge counter; best combo
            // updates as a max-value tracker.
            if (PlayerProfile.Instance != null)
            {
                PlayerProfile.Instance.IncrementQuestTracker(QuestTracker.TotalMerges, 1);
                PlayerProfile.Instance.SetQuestTrackerMax(QuestTracker.BestCombo, comboLength);
            }

            if (MergEraAudio.Instance != null)
            {
                if (comboLength >= 3 || nextLevel >= 8) MergEraAudio.Instance.PlayBigMerge();
                else if (comboLength >= 2) MergEraAudio.Instance.PlayCombo();
                else MergEraAudio.Instance.PlayMerge();
            }

            if ((int)nextData.era > (int)highestEra)
            {
                highestEra = nextData.era;
                OnEraReached?.Invoke(highestEra);
                Debug.Log($"MergEra: entered new era → {highestEra}");
            }

            Debug.Log($"Merged → {nextData.displayName} (L{nextLevel}). +{totalXp} XP (combo x{comboLength}). Score {score}");
        }

        void AddScore(int delta)
        {
            score += delta;
            OnScoreChanged?.Invoke(score);
        }

        void AwardXp(int amount, int combo)
        {
            if (PlayerProfile.Instance != null) PlayerProfile.Instance.AddXp(amount);
        }

        public void ClampActiveToPlayfield()
        {
            if (playfield == null || ActiveObject == null) return;
            ActiveObject.ClampHorizontal(playfield.LeftWallX, playfield.RightWallX);
        }

        // ===== Chaos Swap =====
        public enum ChaosSwapOutcome { Upgrade, Downgrade, Penalty }

        [Header("Chaos Swap economy (gems)")]
        public int chaosPreviewCost = 20;
        public int chaosGuaranteeCost = 30;
        public int chaosCancelCost = 50;

        public ChaosSwapPanel chaosSwapPanel;
        public OutOfLivesPanel outOfLivesPanel;

        // ===== Mid-level boosters =====

        /// Fires when Time Slow becomes active or expires. HUD subscribes to dim/glow the button.
        public System.Action<bool> OnTimeSlowActiveChanged;
        Coroutine timeSlowRoutine;

        public bool IsTimeSlowActive => timeSlowRoutine != null;

        // Hammer arm/fire state. The HUD button toggles armed; TouchInputController routes
        // a tap-on-placed to TryFireHammerOn when armed.
        public bool HammerArmed { get; private set; }
        public System.Action<bool> OnHammerArmedChanged;

        /// Activate Time Slow: drop FallSpeedMultiplier and refresh every existing piece's
        /// gravity so the change is felt immediately. After the duration, restore.
        public bool TryActivateTimeSlow()
        {
            if (gameOver || levelComplete) return false;
            if (timeSlowRoutine != null) return false; // already active — don't stack
            if (PlayerProfile.Instance == null) return false;
            if (PlayerProfile.Instance.GetBoosterCount(Boosters.TimeSlow) <= 0) return false;

            PlayerProfile.Instance.TryConsumeBooster(Boosters.TimeSlow);
            timeSlowRoutine = StartCoroutine(TimeSlowRoutine());
            OnTimeSlowActiveChanged?.Invoke(true);
            return true;
        }

        System.Collections.IEnumerator TimeSlowRoutine()
        {
            // Snapshot the in-effect multiplier (could be 1.4 on a "fast" level modifier).
            float restore = MergeObject.FallSpeedMultiplier;
            MergeObject.FallSpeedMultiplier = restore * Boosters.TimeSlowMultiplier;
            ApplyFallSpeedToAll();

            yield return new WaitForSeconds(Boosters.TimeSlowDurationSeconds);

            MergeObject.FallSpeedMultiplier = restore;
            ApplyFallSpeedToAll();
            timeSlowRoutine = null;
            OnTimeSlowActiveChanged?.Invoke(false);
        }

        void ApplyFallSpeedToAll()
        {
            var all = FindObjectsByType<MergeObject>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null) all[i].RefreshGravity();
            }
        }

        // ----- Hammer -----

        /// HUD button entry point: arm if not armed, disarm if armed. Refuses if the level
        /// isn't actively running or the player has no charges.
        public void ToggleHammerArm()
        {
            if (HammerArmed)
            {
                SetHammerArmed(false);
                return;
            }
            if (gameOver || levelComplete) return;
            if (PlayerProfile.Instance == null) return;
            if (PlayerProfile.Instance.GetBoosterCount(Boosters.Hammer) <= 0) return;
            SetHammerArmed(true);
        }

        void SetHammerArmed(bool armed)
        {
            if (HammerArmed == armed) return;
            HammerArmed = armed;
            OnHammerArmedChanged?.Invoke(armed);
        }

        /// Called by TouchInputController when the player taps a placed piece while armed.
        /// Upgrades that piece by one tier (consumes a charge) and disarms.
        public bool TryFireHammerOn(MergeObject target)
        {
            if (!HammerArmed) return false;
            if (target == null || !target.IsPlaced || target.Data == null) return false;
            if (target.IsPenalty) return false;
            if (PlayerProfile.Instance == null) return false;
            if (PlayerProfile.Instance.GetBoosterCount(Boosters.Hammer) <= 0)
            {
                SetHammerArmed(false);
                return false;
            }

            int nextLevel = target.Level + 1;
            var nextData = chain != null ? chain.Get(nextLevel) : null;
            if (nextData == null)
            {
                // Already at the max tier — feedback would be nice but we just leave the piece
                // alone and disarm (don't waste the charge).
                SetHammerArmed(false);
                return false;
            }

            PlayerProfile.Instance.TryConsumeBooster(Boosters.Hammer);

            Vector3 pos = target.transform.position;
            Destroy(target.gameObject);

            var spawned = spawner != null ? spawner.Create(nextData, pos, controllable: false) : null;
            if (spawned != null) spawned.PlayPopAnimation();

            // Quick visual / audio celebration so the hammer feels satisfying.
            MergeFx.Burst(pos, MergEraStyle.TileFace(nextData), 18, speed: 5f, lifetime: 0.55f);
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.08f, 0.12f);
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayMerge();

            // Score + XP — modest payout (half a normal merge's value).
            int xp = Mathf.Max(1, nextData.xpReward / 2);
            AddScore(xp);
            AwardXp(xp, 1);

            // Challenge progression: count the hammer's tier-up toward the target-tile goal.
            var challenge = CurrentChallenge;
            if (challenge != null && challenge.HasTileGoal && nextLevel >= challenge.targetTileLevel)
                producedTargetTiles++;
            challengeCheckPending = true;
            OnChallengeProgressChanged?.Invoke();

            if ((int)nextData.era > (int)highestEra)
            {
                highestEra = nextData.era;
                OnEraReached?.Invoke(highestEra);
            }

            SetHammerArmed(false);
            return true;
        }

        /// Fire the Magic Merge in-game booster: scan the board for two same-tier placed
        /// pieces, then trigger the regular merge logic on them. Returns true on success;
        /// false if there's no pair to merge OR the player has no charges OR a level isn't
        /// active. Consumes one inventory charge on success.
        public bool TryUseMagicMerge()
        {
            if (gameOver || levelComplete) return false;
            if (PlayerProfile.Instance == null) return false;
            if (PlayerProfile.Instance.GetBoosterCount(Boosters.MagicMerge) <= 0) return false;

            // Find a matching pair amongst placed pieces. Prefer higher tiers — gives the
            // player the most impactful merge for their booster.
            var placed = FindObjectsByType<MergeObject>();
            MergeObject best1 = null;
            MergeObject best2 = null;
            int bestLevel = -1;
            for (int i = 0; i < placed.Length; i++)
            {
                var a = placed[i];
                if (a == null || !a.IsPlaced || a.Data == null || a.IsPenalty) continue;
                for (int j = i + 1; j < placed.Length; j++)
                {
                    var b = placed[j];
                    if (b == null || !b.IsPlaced || b.Data == null || b.IsPenalty) continue;
                    if (a.Level != b.Level) continue;
                    if (a.Level > bestLevel)
                    {
                        bestLevel = a.Level;
                        best1 = a;
                        best2 = b;
                    }
                }
            }

            if (best1 == null || best2 == null)
            {
                Debug.Log("MergEra: Magic Merge found no matching pair.");
                return false;
            }

            // Spend the charge BEFORE triggering the merge so re-entrant events can't double-consume.
            PlayerProfile.Instance.TryConsumeBooster(Boosters.MagicMerge);

            // Route through the existing merge handler so all the polish (XP, audio, particles,
            // combo floater, quest tracker) fires identically to an organic merge.
            HandleMergeRequested(best1, best2);
            return true;
        }

        ChaosSwapOutcome pendingPreviewOutcome;
        bool hasPendingPreview;

        /// Up-swipe from the touch controller: pauses the falling piece and opens the panel
        /// (if wired). If no panel is available, falls through to a free random roll so the
        /// gesture still works.
        public void TriggerChaosSwap()
        {
            var active = ActiveObject;
            if (active == null || !active.IsControllable || active.ChaosLocked) return;
            if (chain == null) return;

            // Honor the per-level modifier — some challenges disable Chaos Swap entirely.
            if (CurrentChallenge != null && CurrentChallenge.disableChaosSwap)
            {
                Debug.Log("MergEra: Chaos Swap disabled by this level's modifier.");
                return;
            }

            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayChaos();

            if (chaosSwapPanel != null)
            {
                active.Pause();
                chaosSwapPanel.Show();
            }
            else
            {
                ApplyChaosSwap(RollOutcome());
            }
        }

        public void ChaosSwapFree() => ApplyChaosSwap(RollOutcome());

        public bool TryChaosSwapPreview(out ChaosSwapOutcome outcome)
        {
            outcome = ChaosSwapOutcome.Penalty;
            if (PlayerProfile.Instance == null) return false;
            if (!PlayerProfile.Instance.SpendGems(chaosPreviewCost)) return false;
            pendingPreviewOutcome = RollOutcome();
            hasPendingPreview = true;
            outcome = pendingPreviewOutcome;
            return true;
        }

        public void ChaosSwapAcceptPreview()
        {
            if (!hasPendingPreview) return;
            hasPendingPreview = false;
            ApplyChaosSwap(pendingPreviewOutcome);
        }

        public bool TryChaosSwapCancelPreview()
        {
            if (!hasPendingPreview) return false;
            if (PlayerProfile.Instance == null) return false;
            if (!PlayerProfile.Instance.SpendGems(chaosCancelCost)) return false;
            hasPendingPreview = false;
            CancelChaosSwap();
            return true;
        }

        public bool TryChaosSwapGuaranteeUpgrade()
        {
            if (PlayerProfile.Instance == null) return false;
            if (!PlayerProfile.Instance.SpendGems(chaosGuaranteeCost)) return false;
            ApplyChaosSwap(ChaosSwapOutcome.Upgrade);
            return true;
        }

        public void CancelChaosSwap()
        {
            hasPendingPreview = false;
            var active = ActiveObject;
            if (active != null && active.IsPaused) active.Resume();
        }

        ChaosSwapOutcome RollOutcome()
        {
            float roll = Random.value;
            if (roll < chaosUpgradeChance) return ChaosSwapOutcome.Upgrade;
            if (roll < chaosUpgradeChance + chaosDowngradeChance) return ChaosSwapOutcome.Downgrade;
            return ChaosSwapOutcome.Penalty;
        }

        void ApplyChaosSwap(ChaosSwapOutcome outcome)
        {
            var active = ActiveObject;
            if (active == null || chain == null) return;
            if (active.IsPaused) active.Resume();

            int newLevel = active.Level;
            bool penalty = false;
            switch (outcome)
            {
                case ChaosSwapOutcome.Upgrade:   newLevel = Mathf.Min(active.Level + 1, chain.MaxLevel); break;
                case ChaosSwapOutcome.Downgrade: newLevel = Mathf.Max(active.Level - 1, 1); break;
                case ChaosSwapOutcome.Penalty:   newLevel = active.Level; penalty = true; break;
            }
            ReplaceActive(newLevel, penalty);
        }

        void ReplaceActive(int newLevel, bool isPenalty)
        {
            var active = ActiveObject;
            if (active == null) return;

            var data = chain.Get(newLevel);
            if (data == null) return;

            Vector3 pos = active.transform.position;
            var swapped = spawner.Create(data, pos, controllable: true);
            swapped.IsPenalty = isPenalty;
            if (isPenalty)
            {
                var sr = swapped.GetComponent<SpriteRenderer>();
                if (sr != null) sr.color = new Color(0.15f, 0.15f, 0.15f);
            }
            swapped.LockForChaosSwap();
            spawner.ReplaceActive(swapped);
        }

        // ===== Push & Destroy (Phase 1 stubs that work but aren't polished) =====
        public void PushPlacedObject(MergeObject target, Vector2 impulse)
        {
            if (target == null || !target.IsPlaced) return;
            var rb = target.GetComponent<Rigidbody2D>();
            if (rb == null) return;
            rb.AddForce(impulse, ForceMode2D.Impulse);
        }

        // ===== Restart / Continue =====
        public void StartNextChallenge()
        {
            int next = Mathf.Min(currentChallengeLevel + 1, MergEraLevelCatalog.MaxLevel);
            StartChallenge(next);
        }

        public void StartChallenge(int challengeLevel)
        {
            StartChallenge(challengeLevel, null);
        }

        /// activeBoosterIds: collection of Boosters.* IDs the player toggled on in the preview.
        /// For each selected booster: if the player has a charge in their inventory we
        /// consume that (free); otherwise we spend the gem cost. If they can't pay for any
        /// of the gem-cost boosters the call no-ops without consuming a life.
        public void StartChallenge(int challengeLevel, System.Collections.Generic.ICollection<string> activeBoosterIds)
        {
            var inventoryConsume = new System.Collections.Generic.List<string>();
            var gemCostBoosters = new System.Collections.Generic.List<string>();
            int totalGemCost = 0;

            if (activeBoosterIds != null)
            {
                foreach (var id in activeBoosterIds)
                {
                    var def = Boosters.Find(id);
                    if (def == null) continue;
                    if (PlayerProfile.Instance != null && PlayerProfile.Instance.GetBoosterCount(id) > 0)
                    {
                        inventoryConsume.Add(id);
                    }
                    else
                    {
                        gemCostBoosters.Add(id);
                        totalGemCost += def.gemCost;
                    }
                }
            }

            // Pay the gem portion up-front. If it fails we abort — partial spend would surprise
            // the player. The preview panel only allows toggling boosters the player can afford.
            if (totalGemCost > 0)
            {
                if (PlayerProfile.Instance == null) return;
                if (!PlayerProfile.Instance.SpendGems(totalGemCost))
                {
                    Debug.LogWarning("MergEra: not enough gems for selected boosters; challenge not started.");
                    return;
                }
            }

            // Lives gate: every level attempt costs one heart. If the player is out, open
            // the modal and abort. The modal grants a life (via ad / gems) and the player
            // can tap their way back in.
            if (PlayerProfile.Instance != null && !PlayerProfile.Instance.TryConsumeLife())
            {
                // Refund the booster gems if we couldn't actually start the level. Inventory
                // charges weren't consumed yet, so they stay in storage.
                if (totalGemCost > 0) PlayerProfile.Instance.GrantGems(totalGemCost);
                if (outOfLivesPanel != null) outOfLivesPanel.Show();
                return;
            }

            // Now actually consume inventory charges — we know the level will start.
            if (PlayerProfile.Instance != null)
            {
                foreach (var id in inventoryConsume) PlayerProfile.Instance.TryConsumeBooster(id);
            }

            currentChallengeLevel = Mathf.Clamp(challengeLevel, 1, MergEraLevelCatalog.MaxLevel);
            if (playfield != null) playfield.SetBackgroundForLevel(currentChallengeLevel);
            ApplyChallengeModifiers(CurrentChallenge);
            ApplyBoosters(activeBoosterIds);
            RestartGame();
        }

        void ApplyBoosters(System.Collections.Generic.ICollection<string> ids)
        {
            boosterExtraMoves = 0;
            boosterExtraDestroys = 0;
            boosterSpawnTierBonus = 0;
            if (ids == null) return;

            foreach (var id in ids)
            {
                switch (id)
                {
                    case Boosters.ExtraMoves:
                        boosterExtraMoves += Boosters.ExtraMovesAmount;
                        break;
                    case Boosters.ExtraDestroys:
                        boosterExtraDestroys += Boosters.ExtraDestroysAmount;
                        break;
                    case Boosters.PowerStart:
                        boosterSpawnTierBonus += Boosters.PowerStartTierBonus;
                        break;
                }
            }

            // Spawn-tier bonus stacks on top of the level's existing cap.
            if (spawner != null && boosterSpawnTierBonus != 0)
            {
                int basis = spawner.maxSpawnTierOverride > 0
                    ? spawner.maxSpawnTierOverride
                    : (chain != null ? chain.maxSpawnLevel : 1);
                int max = chain != null ? chain.MaxLevel : 99;
                spawner.maxSpawnTierOverride = Mathf.Clamp(basis + boosterSpawnTierBonus, 1, max);
            }
        }

        /// Push per-level modifier values into the systems that consume them. Restored to
        /// defaults inside this same method whenever the level lacks the modifier (so the
        /// next level starts from a clean slate).
        void ApplyChallengeModifiers(MergEraLevelDefinition challenge)
        {
            // Spawn-tier cap: tells the spawner the highest tier it can roll.
            if (spawner != null)
            {
                spawner.maxSpawnTierOverride = challenge != null ? challenge.maxSpawnTier : 0;
                // Puzzle levels disable the falling-piece spawner entirely. The player
                // interacts with pre-placed tiles via tap-to-merge — no new pieces fall.
                spawner.disabled = challenge != null && challenge.IsPuzzle;
            }
            // Fall-speed multiplier: applied at MergeObject.Setup via the static field.
            MergeObject.FallSpeedMultiplier = challenge != null && challenge.fallSpeedMultiplier > 0f
                ? challenge.fallSpeedMultiplier
                : 1f;
        }

        public void RestartGame()
        {
            // Stop a running Time Slow so it doesn't bleed into the new run with a stale value.
            if (timeSlowRoutine != null)
            {
                StopCoroutine(timeSlowRoutine);
                timeSlowRoutine = null;
                OnTimeSlowActiveChanged?.Invoke(false);
            }
            // Disarm the hammer between runs so a leftover armed state doesn't fire on the
            // first tap of the new level.
            if (HammerArmed) SetHammerArmed(false);

            // Wipe every MergeObject in the scene.
            var all = FindObjectsByType<MergeObject>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null) Destroy(all[i].gameObject);
            }

            score = 0;
            highestEra = Era.Prehistory;
            comboLength = 0;
            lastMergeTime = 0f;
            overflowTimer = 0f;
            gameOver = false;
            levelComplete = false;
            freeDestroysRemaining = freeDestroysPerSession + boosterExtraDestroys;
            coinsAtSessionStart = PlayerProfile.Instance != null ? PlayerProfile.Instance.data.coins : 0;
            ResetChallengeProgress();

            OnScoreChanged?.Invoke(score);
            OnEraReached?.Invoke(highestEra);
            OnRestart?.Invoke();

            // Puzzle levels seed the board BEFORE the spawner kicks the first falling piece,
            // so the player drops onto a populated setup (Candy-Crush-style chain triggers).
            PopulatePuzzleBoardIfNeeded();

            if (spawner != null) spawner.HardReset();
        }

        /// Place the pre-filled tile layout from the current level definition. No-op for
        /// Falling-mode levels or when the definition has no layout. Safe to call multiple
        /// times — RestartGame already wipes existing tiles right before this.
        void PopulatePuzzleBoardIfNeeded()
        {
            var challenge = CurrentChallenge;
            if (challenge == null || !challenge.IsPuzzle) return;
            if (spawner == null || playfield == null) return;

            var layout = challenge.prefilledTiers;
            int maxTier = chain != null ? chain.MaxLevel : 99;

            for (int row = 0; row < layout.Length; row++)
            {
                var cells = layout[row];
                if (cells == null) continue;
                for (int col = 0; col < cells.Length; col++)
                {
                    int cell = cells[col];
                    if (cell == 0) continue;
                    Vector3 pos = playfield.GridCellWorldPos(col, row);
                    if (cell < 0)
                    {
                        // Negative value = frozen blocker. We still spawn a tier-1 tile (for
                        // the size + physics setup) then immediately convert it via
                        // MarkAsBlocker() so it renders as ice and refuses to merge.
                        var blocker = spawner.SpawnAt(1, pos);
                        if (blocker != null) blocker.MarkAsBlocker();
                    }
                    else
                    {
                        int clampedTier = Mathf.Clamp(cell, 1, maxTier);
                        var tile = spawner.SpawnAt(clampedTier, pos);
                        // 0.4s cooldown so same-tier neighbours don't auto-merge at spawn.
                        if (tile != null) tile.MergeCooldownUntil = Time.time + 0.4f;
                    }
                }
            }
        }

        /// Puzzle-mode entry point: the touch controller calls this when the player taps a
        /// second tile after selecting a first. Validates same-tier + adjacency, then runs
        /// the standard merge pipeline. Returns true iff the merge actually fired.
        public bool TryTapMerge(MergeObject a, MergeObject b)
        {
            if (a == null || b == null || a == b) return false;
            if (!IsPuzzleMode) return false;
            if (gameOver || levelComplete) return false;
            if (a.IsBlocker || b.IsBlocker) return false;
            if (a.IsPenalty || b.IsPenalty) return false;
            if (!a.IsPlaced || !b.IsPlaced) return false;
            if (a.Level != b.Level) return false;

            // Adjacency check — diagonal allowed. Slightly more than √2 cells so corner
            // taps register even when physics has nudged tiles slightly off-grid.
            float maxDist = playfield != null ? playfield.GridCellWorldSize * 1.6f : 1.6f;
            if ((a.transform.position - b.transform.position).sqrMagnitude > maxDist * maxDist) return false;

            HandleMergeRequested(a, b);
            // Each successful tap-merge is one "move" in puzzle mode — the player gets
            // a fixed budget per level just like in Candy Crush.
            movesUsed++;
            challengeCheckPending = true;
            OnChallengeProgressChanged?.Invoke();
            return true;
        }

        /// Drop one fresh tile from above the board after a puzzle merge. Picks a column
        /// with low fill so the board self-balances; tier is the level's `EffectiveRefillTier`
        /// so the player keeps having material that can chain up toward the goal.
        void ReplenishPuzzleBoard()
        {
            var challenge = CurrentChallenge;
            if (challenge == null || !challenge.IsPuzzle || !challenge.puzzleAutoRefill) return;
            if (spawner == null || playfield == null) return;

            int columns = Mathf.Max(1, playfield.gridColumns);
            int[] perColCount = new int[columns];
            float cellSize = playfield.GridCellWorldSize;
            float leftEdge = -playfield.halfWidth;

            var all = FindObjectsByType<MergeObject>();
            for (int i = 0; i < all.Length; i++)
            {
                var o = all[i];
                if (o == null) continue;
                int col = Mathf.Clamp(Mathf.FloorToInt((o.transform.position.x - leftEdge) / cellSize), 0, columns - 1);
                perColCount[col]++;
            }

            // Choose the column with the fewest tiles — ties broken by random so consecutive
            // refills feel organic rather than always-leftmost.
            int targetCol = 0;
            int minCount = perColCount[0];
            for (int c = 1; c < columns; c++)
            {
                if (perColCount[c] < minCount)
                {
                    targetCol = c;
                    minCount = perColCount[c];
                }
                else if (perColCount[c] == minCount && Random.value < 0.5f)
                {
                    targetCol = c;
                }
            }

            int spawnRow = playfield.gridRows; // one row above the top so it falls naturally
            Vector3 pos = playfield.GridCellWorldPos(targetCol, spawnRow);
            int tier = Mathf.Clamp(challenge.EffectiveRefillTier, 1, chain != null ? chain.MaxLevel : 99);
            spawner.SpawnAt(tier, pos);
        }

        /// Find any blocker tiles whose centre is within ~1 grid cell of the merge midpoint
        /// and destroy them. Each cleared blocker counts toward the level's blocker goal.
        void ClearBlockersNear(Vector3 mergeMidpoint)
        {
            if (playfield == null) return;
            // 1.7 cells covers blockers adjacent to either merging tile (max dist from
            // midpoint ≈ 1.5 cells) including diagonals (√2 ≈ 1.41). Two-cells-away stays
            // out of range so design intent — local cascades — is preserved.
            float radius = playfield.GridCellWorldSize * 1.7f;
            float radiusSqr = radius * radius;

            var all = FindObjectsByType<MergeObject>();
            for (int i = 0; i < all.Length; i++)
            {
                var o = all[i];
                if (o == null || !o.IsBlocker) continue;
                if ((o.transform.position - mergeMidpoint).sqrMagnitude > radiusSqr) continue;

                MergeFx.Burst(o.transform.position, new Color(0.78f, 0.92f, 1f), 18,
                    speed: 4.5f, lifetime: 0.5f);
                Destroy(o.gameObject);
                blockersCleared++;
            }
        }

        /// "Watch ad to continue" — clears the placed pieces that crossed the game-over line,
        /// resets the overflow timer, and resumes play. In future phases this is gated by an ad reward.
        public void Continue()
        {
            var all = FindObjectsByType<MergeObject>();
            for (int i = 0; i < all.Length; i++)
            {
                var o = all[i];
                if (o == null || !o.IsPlaced || o.Data == null) continue;
                float top = o.transform.position.y + o.GameplayRadius;
                if (top > gameOverLineY) Destroy(o.gameObject);
            }
            overflowTimer = 0f;
            gameOver = false;
            levelComplete = false;
            if (MovesRemaining <= 0) movesUsed = Mathf.Max(0, movesUsed - 5);
            OnChallengeProgressChanged?.Invoke();
            if (spawner != null) spawner.HardReset();
        }

        [Header("Destroy economy")]
        public int freeDestroysPerSession = 3;
        public int gemDestroyCost = 40;
        public ConfirmDialog confirmDialog;

        public int freeDestroysRemaining = 3;
        public void RequestDestroy(MergeObject target)
        {
            if (target == null || !target.IsPlaced) return;
            if (CurrentChallenge != null && CurrentChallenge.disableDestroy)
            {
                Debug.Log("MergEra: Destroy disabled by this level's modifier.");
                return;
            }
            if (freeDestroysRemaining > 0)
            {
                freeDestroysRemaining--;
                Destroy(target.gameObject);
                return;
            }

            // No free destroys left — ask the player to spend gems.
            if (confirmDialog == null)
            {
                Debug.Log($"MergEra: out of free destroys and no ConfirmDialog wired — needed {gemDestroyCost} gems.");
                return;
            }

            int cost = gemDestroyCost;
            var captured = target;
            confirmDialog.Show(
                title: "Destroy block?",
                message: $"Pay {cost} gems to destroy this piece?",
                confirmLabel: $"Pay {cost}",
                cancelLabel: "Cancel",
                onConfirm: () =>
                {
                    if (captured == null) return;
                    if (PlayerProfile.Instance == null) return;
                    if (!PlayerProfile.Instance.SpendGems(cost)) return;
                    Destroy(captured.gameObject);
                });
        }

        MergeChain AutoLocateChain()
        {
#if UNITY_EDITOR
            string[] guids = UnityEditor.AssetDatabase.FindAssets("t:MergeChain");
            if (guids != null && guids.Length > 0)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
                return UnityEditor.AssetDatabase.LoadAssetAtPath<MergeChain>(path);
            }
#endif
            return null;
        }
    }
}
