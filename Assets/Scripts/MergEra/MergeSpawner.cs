using UnityEngine;

namespace MergEra
{
    public class MergeSpawner : MonoBehaviour
    {
        [Header("References")]
        public MergeChain chain;
        public PlayfieldSetup playfield;

        [Header("Spawn")]
        [Tooltip("Vertical position (world Y) at which new objects appear.")]
        public float spawnHeight = 4.5f;
        [Tooltip("Seconds between an object being released and the next one spawning.")]
        public float respawnDelay = 0.45f;

        public MergeObject Active { get; private set; }
        public MergeObject Preview { get; private set; }

        public System.Action<MergeObject> OnSpawned;
        public System.Action<MergeObject, MergeObject> OnMergeRequested;
        public System.Action<MergeObjectData> OnNextChanged;

        public int NextLevel => nextLevel;
        public MergeObjectData NextData => chain != null ? chain.Get(nextLevel) : null;

        int nextLevel = 1;
        float respawnTimer;
        bool awaitingRespawn;

        void Start()
        {
            if (chain == null || chain.MaxLevel == 0)
            {
                Debug.LogError("MergeSpawner: no chain assigned. Run MergEra > Generate Merge Chain.");
                enabled = false;
                return;
            }
            if (playfield == null) playfield = FindAnyObjectByType<PlayfieldSetup>();
            RollNextLevel();
            SpawnActive();
        }

        /// When true, the spawner stops producing controllable falling pieces entirely.
        /// Used by puzzle-mode levels where the player only interacts with pre-placed tiles
        /// via tap-to-merge. `Create()` and `SpawnAt()` still work — the manager calls them
        /// to populate the board at level start regardless of this flag.
        public bool disabled;

        void Update()
        {
            if (disabled) return;
            if (!awaitingRespawn) return;
            respawnTimer -= Time.deltaTime;
            if (respawnTimer <= 0f)
            {
                awaitingRespawn = false;
                SpawnActive();
            }
        }

        public void ReleaseActive()
        {
            if (Active == null) return;
            Active.Release();
            Active = null;
            awaitingRespawn = true;
            respawnTimer = respawnDelay;
        }

        void HandleActivePlaced(MergeObject obj)
        {
            if (Active == obj)
            {
                Active = null;
                awaitingRespawn = true;
                respawnTimer = respawnDelay;
            }
        }

        void SpawnActive()
        {
            var data = chain.Get(nextLevel);
            if (data == null) return;
            Active = Create(data, new Vector3(0f, spawnHeight, 0f), controllable: true);
            Active.OnPlaced += HandleActivePlaced;
            OnSpawned?.Invoke(Active);
            RollNextLevel();
        }

        /// Per-challenge override on the highest tier the spawner is allowed to roll.
        /// 0 = use the chain's default. Set by MergeGameManager when starting a level.
        public int maxSpawnTierOverride;

        void RollNextLevel()
        {
            int chainMax = Mathf.Clamp(chain.maxSpawnLevel, 1, chain.MaxLevel);
            int max = maxSpawnTierOverride > 0
                ? Mathf.Clamp(maxSpawnTierOverride, 1, chain.MaxLevel)
                : chainMax;
            nextLevel = Random.Range(1, max + 1);
            OnNextChanged?.Invoke(chain.Get(nextLevel));
        }

        public MergeObject Create(MergeObjectData data, Vector3 worldPos, bool controllable)
        {
            GameObject go = new GameObject("MergeObject");
            go.transform.position = worldPos;
            go.transform.SetParent(transform, true);

            // Required components are auto-added thanks to RequireComponent on MergeObject.
            var obj = go.AddComponent<MergeObject>();
            if (playfield != null) obj.blockWorldSizeOverride = playfield.TileWorldSize;
            obj.Setup(data, controllable);
            obj.OnMergeRequested += (a, b) => OnMergeRequested?.Invoke(a, b);
            return obj;
        }

        public MergeObject SpawnAt(int level, Vector3 worldPos)
        {
            var data = chain.Get(level);
            if (data == null) return null;
            return Create(data, worldPos, controllable: false);
        }

        /// Drop any tracked active piece and re-seed the spawn loop. Call from MergeGameManager.RestartGame / Continue.
        public void HardReset()
        {
            if (Active != null)
            {
                Active.OnPlaced -= HandleActivePlaced;
                Destroy(Active.gameObject);
                Active = null;
            }
            awaitingRespawn = false;
            respawnTimer = 0f;
            RollNextLevel();
            if (!disabled) SpawnActive();
        }

        /// Replace the currently-active falling piece with a different one (e.g. after Chaos Swap).
        public void ReplaceActive(MergeObject replacement)
        {
            if (Active != null && Active != replacement)
            {
                Active.OnPlaced -= HandleActivePlaced;
                Destroy(Active.gameObject);
            }
            Active = replacement;
            if (replacement != null)
            {
                replacement.OnPlaced -= HandleActivePlaced;
                replacement.OnPlaced += HandleActivePlaced;
            }
        }
    }
}
