using System.Collections.Generic;
using UnityEngine;

namespace MergEra
{
    /// Builds the portrait playfield at runtime: orthographic camera, left/right/bottom walls,
    /// and a visual game-over line. Sized so the camera vertical extent matches half the height.
    public class PlayfieldSetup : MonoBehaviour
    {
        [Header("Dimensions (world units)")]
        public float halfWidth = 2.7f;
        public float halfHeight = 5.0f;
        public float wallThickness = 0.4f;

        [Header("Safe play area")]
        [Tooltip("World units reserved for the bottom HUD. The floor is raised by this amount so pieces stay visible.")]
        public float bottomUiReserve = 2.15f;

        [Header("Grid")]
        [Range(2, 8)] public int gridColumns = 5;
        [Range(2, 8)] public int gridRows = 5;
        [Tooltip("How much of each logical grid cell is filled by the visible square.")]
        [Range(0.75f, 1f)] public float gridSquareScale = 0.94f;
        [Tooltip("Tiles use this fraction of the grid cell size, leaving a small visual gap.")]
        [Range(0.75f, 1f)] public float tileFillOfCell = 0.92f;
        public Color gridColorA = new Color(0.60f, 0.78f, 0.82f, 0.12f);
        public Color gridColorB = new Color(0.92f, 0.74f, 0.42f, 0.15f);

        [Header("Game over line")]
        public float gameOverLineY = 2.6f;
        public Color gameOverLineColor = new Color(0.88f, 0.23f, 0.16f, 0.48f);
        public Color dangerZoneColor = new Color(0.72f, 0.08f, 0.06f, 0.07f);

        [Header("Spawn slot indicator")]
        public float spawnSlotY = 3.5f;
        public Color spawnSlotColor = new Color(0.12f, 0.10f, 0.08f, 0.28f);

        [Header("Background")]
        public Color backgroundColor = MergEraStyle.BgPlayfield;
        [Tooltip("Optional full playfield background art. Put a PNG in Assets/Sprites/MergEra/Backgrounds and drag it here.")]
        public Sprite backgroundSprite;
        public Color backgroundSpriteTint = new Color(1f, 1f, 1f, 0.98f);
        [Tooltip("Load one professional background per era from Resources/MergEra/Backgrounds.")]
        public bool useEraBackgrounds = true;
        [Tooltip("If present, load a unique background per level from Resources/MergEra/Backgrounds/Levels/Level_001 etc.")]
        public bool useLevelBackgrounds = true;
        public string levelBackgroundResourcePrefix = "MergEra/Backgrounds/Levels/Level_";
        [Tooltip("Initial challenge level used to pick the first era background before the manager starts.")]
        public int initialChallengeLevel = 1;
        public Sprite[] eraBackgroundSprites = new Sprite[5];

        [Header("Board frame")]
        public Color boardSurfaceColor = new Color(0.07f, 0.08f, 0.09f, 0.28f);
        public Color boardShadowColor = new Color(0.02f, 0.01f, 0.01f, 0.32f);
        public Color wallColor = new Color(0.12f, 0.10f, 0.09f, 1f);
        public Color wallHighlightColor = new Color(0.74f, 0.52f, 0.26f, 0.28f);
        public Color floorColor = new Color(0.17f, 0.12f, 0.10f, 1f);
        public Color floorHighlightColor = new Color(0.73f, 0.47f, 0.20f, 0.9f);

        public float LeftWallX => -halfWidth;
        public float RightWallX => halfWidth;
        public float FloorY => -halfHeight + bottomUiReserve;
        public float GridCellWorldSize => (halfWidth * 2f) / Mathf.Max(1, gridColumns);
        public float GridTopY => FloorY + GridCellWorldSize * Mathf.Max(1, gridRows);
        public float TileWorldSize => GridCellWorldSize * tileFillOfCell;

        /// World position of a grid cell center. `col` 0..gridColumns-1 left-to-right,
        /// `row` 0..gridRows-1 BOTTOM-to-top (row 0 sits on the floor). Used by puzzle-mode
        /// pre-fill so designers can lay out levels in a familiar grid coordinate.
        public Vector3 GridCellWorldPos(int col, int row)
        {
            float cellSize = GridCellWorldSize;
            float x = -halfWidth + (col + 0.5f) * cellSize;
            float y = FloorY + (row + 0.5f) * cellSize;
            return new Vector3(x, y, 0f);
        }

        SpriteRenderer backgroundArtRenderer;
        Vector2 backgroundArtSize;
        float backgroundArtCenterY;

        static readonly string[] EraBackgroundResourceNames =
        {
            "MergEra/Backgrounds/MergEra_Background_01_Prehistory",
            "MergEra/Backgrounds/MergEra_Background_02_Antiquity",
            "MergEra/Backgrounds/MergEra_Background_03_MiddleAges",
            "MergEra/Backgrounds/MergEra_Background_04_Industrial",
            "MergEra/Backgrounds/MergEra_Background_05_Modernity",
        };
        static readonly Dictionary<string, Sprite> BackgroundCache = new Dictionary<string, Sprite>();

        void Awake()
        {
            ResolveEraBackgrounds();
            if (useLevelBackgrounds || useEraBackgrounds)
            {
                var initial = BackgroundForLevel(initialChallengeLevel);
                if (initial != null) backgroundSprite = initial;
            }

            ConfigureCamera();
            float floorY = FloorY;
            gameOverLineY = GridTopY;
            spawnSlotY = Mathf.Min(halfHeight - 0.72f, gameOverLineY + GridCellWorldSize * 0.78f);
            float wallCenterY = (halfHeight + floorY) * 0.5f;
            float wallHeight = halfHeight - floorY + wallThickness;
            BuildBackdrop(floorY);
            BuildGrid(floorY);
            BuildFloor(floorY);
            BuildWall("LeftWall", new Vector2(-halfWidth - wallThickness * 0.5f, wallCenterY), new Vector2(wallThickness, wallHeight));
            BuildWall("RightWall", new Vector2(halfWidth + wallThickness * 0.5f, wallCenterY), new Vector2(wallThickness, wallHeight));
            BuildGameOverLine();
            BuildSpawnSlotHint();
        }

        void BuildBackdrop(float floorY)
        {
            float width = halfWidth * 2f + wallThickness * 2f;
            float height = halfHeight * 2f + wallThickness * 2f;
            float boardHeight = halfHeight - floorY;
            float boardCenterY = (halfHeight + floorY) * 0.5f;

            BuildBackdropSprite("BackdropBase", Vector2.zero, new Vector2(width, height),
                new Color(0.98f, 0.72f, 0.35f, 1f), -60, MergeSprites.Square);
            BuildBackdropSprite("PlayfieldSurfaceShadow", new Vector2(0f, boardCenterY - 0.05f), new Vector2(halfWidth * 2f + 0.16f, boardHeight + 0.16f),
                boardShadowColor, -56, MergeSprites.RoundedRect(28));
            BuildBackdropSprite("PlayfieldSurface", new Vector2(0f, boardCenterY), new Vector2(halfWidth * 2f, boardHeight),
                boardSurfaceColor, -55, MergeSprites.RoundedRect(24));
            if (backgroundSprite != null)
                BuildBackgroundArt(halfWidth * 2f, boardHeight, boardCenterY);
            BuildBackdropSprite("BackdropTopWarmth", new Vector2(0f, halfHeight - 1.2f), new Vector2(width, 2.4f),
                new Color(1f, 0.72f, 0.26f, 0.16f), -54, MergeSprites.Square);
            BuildBackdropSprite("BackdropBottomDepth", new Vector2(0f, -halfHeight + 1.0f), new Vector2(width, 2.0f),
                new Color(0.91f, 0.52f, 0.25f, 0.14f), -54, MergeSprites.Square);

            BuildBackdropSprite("DecoDotLeft", new Vector2(-halfWidth + 0.45f, 1.8f), new Vector2(1.1f, 1.1f),
                new Color(1f, 0.45f, 0.55f, 0.08f), -53, MergeSprites.Circle);
            BuildBackdropSprite("DecoDotRight", new Vector2(halfWidth - 0.55f, -1.2f), new Vector2(1.35f, 1.35f),
                new Color(0.1f, 0.75f, 0.68f, 0.075f), -53, MergeSprites.Circle);
            BuildBackdropSprite("DecoDotSmall", new Vector2(1.35f, 2.75f), new Vector2(0.55f, 0.55f),
                new Color(1f, 0.95f, 0.65f, 0.12f), -53, MergeSprites.Circle);
        }

        void BuildBackgroundArt(float width, float height, float centerY)
        {
            var go = new GameObject("BackgroundArt");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, centerY, 1f);

            backgroundArtRenderer = go.AddComponent<SpriteRenderer>();
            backgroundArtRenderer.sprite = backgroundSprite;
            backgroundArtRenderer.color = backgroundSpriteTint;
            backgroundArtRenderer.sortingOrder = -54;
            backgroundArtSize = new Vector2(width, height);
            backgroundArtCenterY = centerY;
            FitBackgroundArt();
        }

        public void SetBackgroundForLevel(int levelNumber)
        {
            if (!useLevelBackgrounds && !useEraBackgrounds) return;
            var sprite = BackgroundForLevel(levelNumber);
            if (sprite == null) return;
            backgroundSprite = sprite;
            if (backgroundArtRenderer == null) return;
            backgroundArtRenderer.sprite = sprite;
            backgroundArtRenderer.color = backgroundSpriteTint;
            FitBackgroundArt();
        }

        Sprite BackgroundForLevel(int levelNumber)
        {
            int safeLevel = Mathf.Clamp(levelNumber, 1, MergEraLevelCatalog.MaxLevel);
            if (useLevelBackgrounds)
            {
                var levelSprite = LoadBackgroundSprite($"{levelBackgroundResourcePrefix}{safeLevel:000}");
                if (levelSprite != null) return levelSprite;
            }

            ResolveEraBackgrounds();
            if (useEraBackgrounds)
            {
                int era = MergEraLevelCatalog.EraIndexForLevel(safeLevel);
                if (eraBackgroundSprites != null && era >= 0 && era < eraBackgroundSprites.Length)
                {
                    if (eraBackgroundSprites[era] != null) return eraBackgroundSprites[era];
                }
            }
            return backgroundSprite;
        }

        void ResolveEraBackgrounds()
        {
            if (!useEraBackgrounds) return;
            if (eraBackgroundSprites == null || eraBackgroundSprites.Length < EraBackgroundResourceNames.Length)
                eraBackgroundSprites = new Sprite[EraBackgroundResourceNames.Length];

            for (int i = 0; i < EraBackgroundResourceNames.Length; i++)
            {
                if (eraBackgroundSprites[i] != null) continue;
                eraBackgroundSprites[i] = LoadBackgroundSprite(EraBackgroundResourceNames[i]);
            }
        }

        static Sprite LoadBackgroundSprite(string resourcePath)
        {
            if (BackgroundCache.TryGetValue(resourcePath, out var cached)) return cached;

            var sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite != null)
            {
                BackgroundCache[resourcePath] = sprite;
                return sprite;
            }

            var sprites = Resources.LoadAll<Sprite>(resourcePath);
            sprite = sprites != null && sprites.Length > 0 ? sprites[0] : null;
            BackgroundCache[resourcePath] = sprite;
            return sprite;
        }

        void FitBackgroundArt()
        {
            if (backgroundArtRenderer == null) return;
            backgroundArtRenderer.transform.position = new Vector3(0f, backgroundArtCenterY, 1f);

            Vector2 spriteSize = Vector2.one;
            if (backgroundArtRenderer.sprite != null)
            {
                Vector3 boundsSize = backgroundArtRenderer.sprite.bounds.size;
                spriteSize = new Vector2(boundsSize.x, boundsSize.y);
            }
            float scale = Mathf.Max(
                backgroundArtSize.x / Mathf.Max(0.01f, spriteSize.x),
                backgroundArtSize.y / Mathf.Max(0.01f, spriteSize.y));
            backgroundArtRenderer.transform.localScale = new Vector3(scale, scale, 1f);
        }

        void BuildGrid(float floorY)
        {
            int columns = Mathf.Max(1, gridColumns);
            int rows = Mathf.Max(1, gridRows);
            float cellSize = GridCellWorldSize;
            if (cellSize <= 0.05f) return;

            float gridWidth = cellSize * columns;
            float left = -gridWidth * 0.5f;
            float firstX = left + cellSize * 0.5f;
            float firstY = floorY + cellSize * 0.5f;
            for (int col = 0; col < columns; col++)
            {
                for (int row = 0; row < rows; row++)
                {
                    float x = firstX + col * cellSize;
                    float y = firstY + row * cellSize;
                    BuildGridSquare($"GridSquare_{col}_{row}", new Vector2(x, y), col, row);
                }
            }
        }

        void BuildGridSquare(string name, Vector2 center, int col, int row)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(center.x, center.y, 0.5f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = MergeSprites.RoundedRect(18);
            sr.color = ((col + row) % 2 == 0) ? gridColorA : gridColorB;
            sr.sortingOrder = -35;

            float size = GridCellWorldSize * Mathf.Clamp(gridSquareScale, 0.75f, 1f);
            SetSpriteWorldSize(go.transform, sr, new Vector2(size, size));

            var pulse = go.AddComponent<PlayfieldGridSquare>();
            pulse.Setup(sr, sr.color, gridColorB, 0.025f, 0.08f, (col * 0.37f) + (row * 0.19f));
        }

        void BuildSpawnSlotHint()
        {
            var go = new GameObject("SpawnSlotHint");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, spawnSlotY, 0f);

            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.positionCount = 2;
            lr.SetPosition(0, new Vector3(-halfWidth, 0f, 0f));
            lr.SetPosition(1, new Vector3(halfWidth, 0f, 0f));
            lr.startWidth = 0.02f;
            lr.endWidth = 0.02f;
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startColor = spawnSlotColor;
            lr.endColor = spawnSlotColor;
            lr.sortingOrder = 4;
        }

        void ConfigureCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.orthographicSize = halfHeight;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.backgroundColor = backgroundColor;
            cam.clearFlags = CameraClearFlags.SolidColor;
        }

        void BuildWall(string name, Vector2 center, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(center.x, center.y, 0f);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);

            // Collider uses unit size and is scaled by the transform alongside the sprite.
            var box = go.AddComponent<BoxCollider2D>();
            box.size = Vector2.one;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = MergeSprites.Square;
            sr.color = wallColor;
            sr.sortingOrder = -5;

            float innerX = center.x < 0f ? center.x + size.x * 0.5f + 0.035f : center.x - size.x * 0.5f - 0.035f;
            BuildBackdropSprite($"{name}InnerHighlight", new Vector2(innerX, center.y), new Vector2(0.07f, size.y),
                wallHighlightColor, -4, MergeSprites.Square);
        }

        void BuildFloor(float floorY)
        {
            var go = new GameObject("Floor");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, floorY - wallThickness * 0.5f, 0f);
            go.transform.localScale = new Vector3(halfWidth * 2f, wallThickness, 1f);

            var box = go.AddComponent<BoxCollider2D>();
            box.size = Vector2.one;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = MergeSprites.Square;
            sr.color = floorColor;
            sr.sortingOrder = -4;

            BuildBackdropSprite("FloorTopHighlight", new Vector2(0f, floorY + 0.035f), new Vector2(halfWidth * 2f + 0.10f, 0.10f),
                floorHighlightColor, -3, MergeSprites.RoundedRect(12));
            BuildBackdropSprite("FloorLowerShadow", new Vector2(0f, floorY - 0.34f), new Vector2(halfWidth * 2f + 0.16f, 0.28f),
                new Color(0.22f, 0.10f, 0.04f, 0.24f), -5, MergeSprites.RoundedRect(14));
        }

        SpriteRenderer BuildBackdropSprite(string name, Vector2 center, Vector2 size, Color color, int sortingOrder, Sprite sprite)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(center.x, center.y, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            SetSpriteWorldSize(go.transform, sr, size);
            return sr;
        }

        static void SetSpriteWorldSize(Transform target, SpriteRenderer renderer, Vector2 worldSize)
        {
            if (renderer == null || renderer.sprite == null)
            {
                target.localScale = new Vector3(worldSize.x, worldSize.y, 1f);
                return;
            }

            Vector3 spriteSize = renderer.sprite.bounds.size;
            target.localScale = new Vector3(
                worldSize.x / Mathf.Max(0.001f, spriteSize.x),
                worldSize.y / Mathf.Max(0.001f, spriteSize.y),
                1f);
        }

        void BuildGameOverLine()
        {
            BuildBackdropSprite("DangerLimitBand",
                new Vector2(0f, gameOverLineY + 0.10f),
                new Vector2(halfWidth * 2f, 0.20f),
                dangerZoneColor, -31, MergeSprites.Square);

            var go = new GameObject("GameOverLine");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, gameOverLineY, 0f);

            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.positionCount = 2;
            lr.SetPosition(0, new Vector3(-halfWidth, 0f, 0f));
            lr.SetPosition(1, new Vector3(halfWidth, 0f, 0f));
            lr.startWidth = 0.038f;
            lr.endWidth = 0.038f;
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startColor = gameOverLineColor;
            lr.endColor = gameOverLineColor;
            lr.sortingOrder = 5;

            BuildLimitLabel();
        }

        void BuildLimitLabel()
        {
            var go = new GameObject("DangerLimitLabel");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(halfWidth - 0.14f, gameOverLineY + 0.08f, 0f);

            var text = go.AddComponent<TextMesh>();
            text.text = "LIMIT";
            text.fontSize = 28;
            text.characterSize = 0.032f;
            text.anchor = TextAnchor.LowerRight;
            text.alignment = TextAlignment.Right;
            text.color = new Color(0.78f, 0.18f, 0.17f, 0.72f);

            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sortingOrder = 6;
                renderer.material = new Material(Shader.Find("Sprites/Default"));
            }
        }
    }

    public class PlayfieldGridSquare : MonoBehaviour
    {
        SpriteRenderer spriteRenderer;
        Color baseColor;
        Color pulseColor;
        Vector3 baseScale;
        float scaleAmount;
        float colorAmount;
        float phase;

        public void Setup(SpriteRenderer renderer, Color from, Color to, float scalePulse, float colorPulse, float phaseOffset)
        {
            spriteRenderer = renderer;
            baseColor = from;
            pulseColor = to;
            baseScale = transform.localScale;
            scaleAmount = scalePulse;
            colorAmount = colorPulse;
            phase = phaseOffset;
        }

        void Awake()
        {
            baseScale = transform.localScale;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        }

        void Update()
        {
            float t = (Mathf.Sin(Time.time * 0.65f + phase) + 1f) * 0.5f;
            transform.localScale = baseScale * (1f + t * scaleAmount);
            if (spriteRenderer != null)
                spriteRenderer.color = MergEraStyle.Lerp(baseColor, pulseColor, t * colorAmount);
        }
    }
}
