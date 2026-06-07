using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace MergEra
{
    /// Drop this on a single empty GameObject in a scene to run MergEra end-to-end:
    /// it spins up the playfield, spawner, input, and game manager and wires them together.
    public class MergEraSceneBootstrap : MonoBehaviour
    {
        [Tooltip("Optional: assign a MergeChain. If null, the manager will try to auto-locate one in the project.")]
        public MergeChain chain;

        [Header("Playfield Art")]
        [Tooltip("Optional full playfield background. Put a PNG in Assets/Sprites/MergEra/Backgrounds and drag it here.")]
        public Sprite backgroundSprite;
        public Color backgroundSpriteTint = new Color(1f, 1f, 1f, 0.9f);

        TutorialOverlay tutorialRef;
        DailyRewardPanel dailyRef;

        void Awake()
        {
            EnsureEventSystem();

            // Slightly softer than real gravity so the falling piece remains readable and steerable.
            Physics2D.gravity = new Vector2(0f, -18f);

            if (MergEraAudio.Instance == null)
            {
                var audioGo = new GameObject("MergEraAudio");
                audioGo.transform.SetParent(transform, false);
                audioGo.AddComponent<MergEraAudio>();
            }

            if (PlayerProfile.Instance == null)
            {
                var profileGo = new GameObject("PlayerProfile");
                profileGo.transform.SetParent(transform, false);
                profileGo.AddComponent<PlayerProfile>();
            }

            // Locale must initialize after the profile loads (so we know the saved language)
            // and before any UI is built (so panel labels resolve in the right language).
            string lang = PlayerProfile.Instance != null ? PlayerProfile.Instance.data.language : "";
            if (string.IsNullOrEmpty(lang))
            {
                lang = MergEraLocale.DetectDeviceLanguage();
                if (PlayerProfile.Instance != null)
                {
                    PlayerProfile.Instance.data.language = lang;
                    PlayerProfile.Instance.Save();
                }
            }
            MergEraLocale.Initialize(lang);

            var playfieldGo = new GameObject("Playfield");
            playfieldGo.SetActive(false);
            playfieldGo.transform.SetParent(transform, false);
            var playfield = playfieldGo.AddComponent<PlayfieldSetup>();
            playfield.backgroundSprite = backgroundSprite;
            playfield.backgroundSpriteTint = backgroundSpriteTint;
            playfield.initialChallengeLevel = PlayerProfile.Instance != null
                ? PlayerProfile.Instance.data.currentChallengeLevel
                : 1;
            playfieldGo.SetActive(true);

            // Camera exists now (created by PlayfieldSetup if missing). Attach shake.
            if (Camera.main != null && Camera.main.GetComponent<CameraShake>() == null)
                Camera.main.gameObject.AddComponent<CameraShake>();

            var spawner = new GameObject("Spawner").AddComponent<MergeSpawner>();
            spawner.transform.SetParent(transform, false);
            spawner.chain = chain;
            spawner.playfield = playfield;
            spawner.spawnHeight = playfield.spawnSlotY;

            var input = new GameObject("Input").AddComponent<TouchInputController>();
            input.transform.SetParent(transform, false);

            var manager = new GameObject("MergeGameManager").AddComponent<MergeGameManager>();
            manager.transform.SetParent(transform, false);
            manager.chain = chain;
            manager.spawner = spawner;
            manager.playfield = playfield;
            manager.input = input;
            manager.gameOverLineY = playfield.gameOverLineY;

            var housePanel = new GameObject("HousePanel").AddComponent<HousePanel>();
            housePanel.transform.SetParent(transform, false);
            housePanel.profile = PlayerProfile.Instance;

            var adGo = new GameObject("MockAdProvider");
            adGo.transform.SetParent(transform, false);
            var adProvider = adGo.AddComponent<MockAdProvider>();
            adProvider.LoadRewarded();

            var iapGo = new GameObject("MockIapProvider");
            iapGo.transform.SetParent(transform, false);
            var iapProvider = iapGo.AddComponent<MockIapProvider>();

            var gameOverPanel = new GameObject("GameOverPanel").AddComponent<GameOverPanel>();
            gameOverPanel.transform.SetParent(transform, false);
            gameOverPanel.game = manager;
            gameOverPanel.profile = PlayerProfile.Instance;
            gameOverPanel.adProvider = adProvider;

            var levelCompletePanel = new GameObject("LevelCompletePanel").AddComponent<LevelCompletePanel>();
            levelCompletePanel.transform.SetParent(transform, false);
            levelCompletePanel.game = manager;
            levelCompletePanel.profile = PlayerProfile.Instance;

            var chaosSwapPanel = new GameObject("ChaosSwapPanel").AddComponent<ChaosSwapPanel>();
            chaosSwapPanel.transform.SetParent(transform, false);
            chaosSwapPanel.game = manager;
            chaosSwapPanel.profile = PlayerProfile.Instance;
            manager.chaosSwapPanel = chaosSwapPanel;

            var outOfLivesPanel = new GameObject("OutOfLivesPanel").AddComponent<OutOfLivesPanel>();
            outOfLivesPanel.transform.SetParent(transform, false);
            outOfLivesPanel.profile = PlayerProfile.Instance;
            outOfLivesPanel.adProvider = adProvider;
            manager.outOfLivesPanel = outOfLivesPanel;

            var dailyRewardPanel = new GameObject("DailyRewardPanel").AddComponent<DailyRewardPanel>();
            dailyRewardPanel.transform.SetParent(transform, false);
            dailyRewardPanel.profile = PlayerProfile.Instance;
            dailyRef = dailyRewardPanel;

            var eraTransitionPanel = new GameObject("EraTransitionPanel").AddComponent<EraTransitionPanel>();
            eraTransitionPanel.transform.SetParent(transform, false);
            eraTransitionPanel.profile = PlayerProfile.Instance;

            var dailyQuestPanel = new GameObject("DailyQuestPanel").AddComponent<DailyQuestPanel>();
            dailyQuestPanel.transform.SetParent(transform, false);
            dailyQuestPanel.profile = PlayerProfile.Instance;

            var achievementsPanel = new GameObject("AchievementsPanel").AddComponent<AchievementsPanel>();
            achievementsPanel.transform.SetParent(transform, false);
            achievementsPanel.profile = PlayerProfile.Instance;

            var milestonePanel = new GameObject("MilestonePanel").AddComponent<MilestonePanel>();
            milestonePanel.transform.SetParent(transform, false);
            milestonePanel.profile = PlayerProfile.Instance;

            var confirmDialog = new GameObject("ConfirmDialog").AddComponent<ConfirmDialog>();
            confirmDialog.transform.SetParent(transform, false);
            manager.confirmDialog = confirmDialog;

            var profileBackupPanel = new GameObject("ProfileBackupPanel").AddComponent<ProfileBackupPanel>();
            profileBackupPanel.transform.SetParent(transform, false);
            profileBackupPanel.profile = PlayerProfile.Instance;
            profileBackupPanel.confirmDialog = confirmDialog;

            var tutorialOverlay = new GameObject("TutorialOverlay").AddComponent<TutorialOverlay>();
            tutorialOverlay.transform.SetParent(transform, false);
            tutorialOverlay.profile = PlayerProfile.Instance;
            tutorialRef = tutorialOverlay;

            var settingsPanel = new GameObject("SettingsPanel").AddComponent<SettingsPanel>();
            settingsPanel.transform.SetParent(transform, false);
            settingsPanel.profile = PlayerProfile.Instance;
            settingsPanel.confirmDialog = confirmDialog;
            settingsPanel.tutorial = tutorialOverlay;
            settingsPanel.dailyQuestPanel = dailyQuestPanel;
            settingsPanel.achievementsPanel = achievementsPanel;
            settingsPanel.profileBackupPanel = profileBackupPanel;

            var gemStorePanel = new GameObject("GemStorePanel").AddComponent<GemStorePanel>();
            gemStorePanel.transform.SetParent(transform, false);
            gemStorePanel.profile = PlayerProfile.Instance;
            gemStorePanel.iap = iapProvider;

            var levelMapPanel = new GameObject("LevelMapPanel").AddComponent<LevelMapPanel>();
            levelMapPanel.transform.SetParent(transform, false);
            levelMapPanel.game = manager;
            levelMapPanel.profile = PlayerProfile.Instance;
            levelMapPanel.chain = chain;
            levelCompletePanel.levelMapPanel = levelMapPanel;

            var levelPreviewPanel = new GameObject("LevelPreviewPanel").AddComponent<LevelPreviewPanel>();
            levelPreviewPanel.transform.SetParent(transform, false);
            levelPreviewPanel.game = manager;
            levelPreviewPanel.profile = PlayerProfile.Instance;
            levelMapPanel.previewPanel = levelPreviewPanel;

            var hud = new GameObject("HUD").AddComponent<MergEraHUD>();
            hud.transform.SetParent(transform, false);
            hud.game = manager;
            hud.spawner = spawner;
            hud.profile = PlayerProfile.Instance;
            hud.housePanel = housePanel;
            hud.settingsPanel = settingsPanel;
            hud.gemStorePanel = gemStorePanel;
            hud.levelMapPanel = levelMapPanel;
            hud.dailyQuestPanel = dailyQuestPanel;
        }

        void Start()
        {
            if (PlayerProfile.Instance == null) return;

            // First-run tutorial wins if not yet shown.
            if (tutorialRef != null && !PlayerProfile.Instance.data.tutorialShown)
            {
                tutorialRef.Show();
                return;
            }

            // First session of the day → pop the Daily Reward modal so the player sees the streak.
            if (dailyRef != null && PlayerProfile.Instance.IsDailyRewardAvailable())
            {
                dailyRef.Show();
            }
        }

        static void EnsureEventSystem()
        {
            var eventSystem = FindAnyObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                var eventSystemGo = new GameObject("EventSystem");
                eventSystem = eventSystemGo.AddComponent<EventSystem>();
            }

            var uiInput = eventSystem.GetComponent<InputSystemUIInputModule>();
            if (uiInput == null)
            {
                var modules = eventSystem.GetComponents<BaseInputModule>();
                for (int i = 0; i < modules.Length; i++)
                {
                    if (modules[i] != null) modules[i].enabled = false;
                }

                uiInput = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            }

            uiInput.enabled = true;
        }
    }
}
