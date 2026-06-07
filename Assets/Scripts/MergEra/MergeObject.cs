using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MergEra
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class MergeObject : MonoBehaviour
    {
        public MergeObjectData Data { get; private set; }
        public int Level => Data != null ? Data.level : 0;

        public bool IsPlaced { get; private set; }
        public bool IsControllable { get; private set; }
        public bool ChaosLocked { get; private set; }
        public bool IsPenalty { get; set; }
        /// True when this tile is a "frozen" blocker placed in a puzzle layout. Blockers do
        /// not merge; they are cleared when an adjacent merge happens nearby. Set via
        /// `MarkAsBlocker()` immediately after `Setup()`.
        public bool IsBlocker { get; private set; }

        [Tooltip("Gravity scale applied while the player is steering the falling piece. Lower = slower drift.")]
        public float controllableGravityScale = 0.10f;
        [Tooltip("Gravity scale once the piece has been placed or released.")]
        public float placedGravityScale = 1f;
        [Tooltip("Slightly shrinks the collider inside the tile bounds so blocks settle cleanly without visual gaps.")]
        [Range(0.65f, 1f)] public float colliderVisibleScale = 0.96f;
        [Tooltip("Global size boost for square merge blocks.")]
        [Range(0.8f, 2f)] public float blockSizeMultiplier = 1.35f;
        [Tooltip("If set by the playfield/spawner, all tiles use this exact world size so they fit the grid.")]
        public float blockWorldSizeOverride;
        [Tooltip("How much of the square block is occupied by the coloured inner face.")]
        [Range(0.65f, 0.96f)] public float faceFillOfBlock = 0.86f;
        [Tooltip("Keep the old 2/4/8 value label visible even when object sprite art exists.")]
        public bool showValueWhenSpriteExists = false;

        Rigidbody2D body;
        BoxCollider2D box;
        SpriteRenderer spriteRenderer;
        SpriteRenderer shadowRenderer;
        SpriteRenderer faceRenderer;
        SpriteRenderer iconRenderer;
        SpriteRenderer shineRenderer;
        Canvas valueCanvas;
        Text valueText;
        float halfBlockSize;
        bool merging;
        static Font cachedTileFont;
        static readonly Dictionary<int, Sprite> fallbackSpritesByLevel = new Dictionary<int, Sprite>();
        static bool fallbackSpritesLoaded;

        public System.Action<MergeObject> OnPlaced;
        public System.Action<MergeObject, MergeObject> OnMergeRequested;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            box = GetComponent<BoxCollider2D>();
            if (box == null) box = gameObject.AddComponent<BoxCollider2D>();

            var capsule = GetComponent<CapsuleCollider2D>();
            if (capsule != null) capsule.enabled = false;

            var oldCircle = GetComponent<CircleCollider2D>();
            if (oldCircle != null) oldCircle.enabled = false;

            spriteRenderer = GetComponent<SpriteRenderer>();
            shadowRenderer = EnsureChildRenderer("TileShadow");
            faceRenderer = EnsureChildRenderer("TileFace");
            iconRenderer = EnsureChildRenderer("ObjectIcon");
            shineRenderer = EnsureChildRenderer("TileShine");
            EnsureValueLabel();
            body.bodyType = RigidbodyType2D.Dynamic;
        }

        /// Real-time after which this tile is allowed to merge. The spawner sets a short
        /// grace period (~0.3s) on puzzle-mode pre-placed tiles so adjacent same-tier
        /// neighbours don't auto-merge before the player gets to act.
        public float MergeCooldownUntil { get; set; }

        public void Setup(MergeObjectData data, bool controllable)
        {
            Data = data;
            IsControllable = controllable;
            IsPlaced = false;
            ChaosLocked = false;
            merging = false;

            gameObject.name = $"Merge_L{data.level}_{data.displayName.Replace(" ", "")}";
            float blockWorldSize = blockWorldSizeOverride > 0.05f
                ? blockWorldSizeOverride
                : data.radius * 2f * blockSizeMultiplier;
            halfBlockSize = blockWorldSize * 0.5f;
            transform.localScale = Vector3.one * blockWorldSize;
            baseScale = transform.localScale; // used by SetSelected() to scale relative to the original tile size

            Color face = MergEraStyle.TileFace(data);
            Color border = MergEraStyle.TileBorder(face);
            Color textColor = MergEraStyle.TileText(face);
            int order = controllable ? 48 : 8;

            shadowRenderer.sprite = MergeSprites.RoundedRect(18);
            shadowRenderer.drawMode = SpriteDrawMode.Sliced;
            shadowRenderer.size = Vector2.one;
            shadowRenderer.color = new Color(0.16f, 0.08f, 0.03f, 0.22f);
            shadowRenderer.transform.localPosition = new Vector3(0.055f, -0.065f, 0f);
            shadowRenderer.transform.localScale = new Vector3(1.03f, 1.03f, 1f);

            spriteRenderer.sprite = MergeSprites.RoundedRect(18);
            spriteRenderer.drawMode = SpriteDrawMode.Sliced;
            spriteRenderer.size = Vector2.one;
            spriteRenderer.color = border;

            faceRenderer.sprite = MergeSprites.RoundedRect(14);
            faceRenderer.drawMode = SpriteDrawMode.Sliced;
            faceRenderer.size = Vector2.one;
            faceRenderer.color = face;
            faceRenderer.transform.localPosition = new Vector3(0f, 0.015f, 0f);
            faceRenderer.transform.localScale = Vector3.one * Mathf.Clamp(faceFillOfBlock, 0.65f, 0.96f);

            shineRenderer.sprite = MergeSprites.RoundedRect(8);
            shineRenderer.drawMode = SpriteDrawMode.Sliced;
            shineRenderer.size = Vector2.one;
            shineRenderer.color = Color.white.With(0.18f);
            shineRenderer.transform.localPosition = new Vector3(0f, 0.31f, 0f);
            shineRenderer.transform.localScale = new Vector3(0.58f, 0.09f, 1f);

            Sprite objectSprite = SpriteForData(data);
            bool hasObjectSprite = objectSprite != null;
            if (hasObjectSprite)
            {
                faceRenderer.color = new Color(1f, 0.95f, 0.84f, 0.92f);
                faceRenderer.transform.localScale = Vector3.one * Mathf.Clamp(faceFillOfBlock, 0.78f, 0.96f);
            }
            ConfigureObjectIcon(data, objectSprite);
            ApplySorting(order);
            ConfigureValueLabel(data, hasObjectSprite, textColor);

            ConfigureBlockCollider();

            body.bodyType = RigidbodyType2D.Dynamic;
            body.mass = data.mass;
            body.linearDamping = 0.15f;
            body.angularDamping = 0.5f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            // Slow descent while the player can still steer; full gravity once placed/released.
            // FallSpeedMultiplier is set per-challenge (faster gravity on time-pressure levels).
            float gravityScale = controllable ? controllableGravityScale : placedGravityScale;
            body.gravityScale = gravityScale * Mathf.Max(0.1f, FallSpeedMultiplier);
        }

        /// Externally-set multiplier on the falling-piece gravity. Defaults to 1; raised by
        /// MergeGameManager on "fast" levels.
        public static float FallSpeedMultiplier = 1f;

        /// Convert this tile into a frozen blocker — it won't merge, won't show its tier
        /// number, and uses an ice-blue palette. Cleared by `MergeGameManager` when a merge
        /// happens within range. Call right after `Setup()`.
        /// Puzzle-mode highlight: scales the tile up slightly and brightens its face so it
        /// reads as "selected" while the player picks the second tile to merge with.
        public bool IsSelected { get; private set; }
        Vector3 baseScale = Vector3.one;
        public void SetSelected(bool selected)
        {
            if (IsSelected == selected) return;
            IsSelected = selected;
            transform.localScale = baseScale * (selected ? 1.12f : 1f);
            if (faceRenderer != null && Data != null)
            {
                Color baseFace = MergEraStyle.TileFace(Data);
                faceRenderer.color = selected ? Color.Lerp(baseFace, Color.white, 0.35f) : baseFace;
            }
        }

        public void MarkAsBlocker()
        {
            IsBlocker = true;
            var iceFace   = new Color(0.78f, 0.92f, 1.00f, 0.95f); // pale ice blue
            var iceShadow = new Color(0.30f, 0.45f, 0.65f, 0.85f); // colder shadow
            if (faceRenderer != null)
            {
                faceRenderer.color = iceFace;
                faceRenderer.transform.localScale = Vector3.one * Mathf.Clamp(faceFillOfBlock, 0.78f, 0.96f);
            }
            if (shadowRenderer != null) shadowRenderer.color = iceShadow;
            // The object icon (creature art) is misleading on a blocker — hide it. Re-enable
            // the value text and replace it with a snowflake glyph so the player reads the
            // tile as "frozen" regardless of whether sprite art existed underneath.
            if (iconRenderer != null) iconRenderer.enabled = false;
            if (valueText != null)
            {
                valueText.enabled = true;
                valueText.text = "❄";
                valueText.color = new Color(0.20f, 0.40f, 0.65f, 1f);
            }
        }

        /// Re-apply the gravity scale using the current `FallSpeedMultiplier`. Called by
        /// the game manager whenever the multiplier changes mid-level (Time Slow booster)
        /// so already-in-flight pieces respond, not just future spawns.
        public void RefreshGravity()
        {
            if (body == null || Data == null) return;
            float baseScale = IsControllable ? controllableGravityScale : placedGravityScale;
            body.gravityScale = baseScale * Mathf.Max(0.05f, FallSpeedMultiplier);
        }

        /// Move horizontally while the object is the active falling piece.
        /// Position-based on X so the player has direct, snappy steering; gravity still pulls Y.
        public void MoveHorizontal(float worldDeltaX)
        {
            if (!IsControllable || ChaosLocked || IsPlaced) return;
            // Cancel any horizontal velocity from previous collisions/forces so steering is crisp.
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            Vector3 p = transform.position;
            p.x += worldDeltaX;
            transform.position = p;
        }

        public void ClampHorizontal(float minX, float maxX)
        {
            Vector3 p = transform.position;
            float r = halfBlockSize > 0f ? halfBlockSize : (Data != null ? Data.radius : 0.5f);
            p.x = Mathf.Clamp(p.x, minX + r, maxX - r);
            transform.position = p;
        }

        public float GameplayRadius => halfBlockSize > 0f ? halfBlockSize : (Data != null ? Data.radius : 0.5f);

        /// Stop steering; full gravity from here on.
        public void Release()
        {
            IsControllable = false;
            body.gravityScale = placedGravityScale * Mathf.Max(0.05f, FallSpeedMultiplier);
            ApplySorting(8);
        }

        public void ApplyDownwardBoost(float force)
        {
            if (IsPlaced) return;
            body.AddForce(Vector2.down * force, ForceMode2D.Force);
        }

        /// Chaos Swap: lock horizontal movement and let the object fall straight down at full gravity.
        public void LockForChaosSwap()
        {
            ChaosLocked = true;
            body.gravityScale = placedGravityScale * Mathf.Max(0.05f, FallSpeedMultiplier);
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            body.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
        }

        public void UnlockChaos()
        {
            ChaosLocked = false;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        Vector2 pausedVelocity;
        float pausedGravity;
        public bool IsPaused { get; private set; }

        /// Freeze the piece in place while a modal panel is open (e.g. Chaos Swap dialog).
        public void Pause()
        {
            if (IsPaused) return;
            IsPaused = true;
            pausedVelocity = body.linearVelocity;
            pausedGravity = body.gravityScale;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.gravityScale = 0f;
            body.bodyType = RigidbodyType2D.Kinematic;
        }

        public void Resume()
        {
            if (!IsPaused) return;
            IsPaused = false;
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = pausedGravity;
            body.linearVelocity = pausedVelocity;
        }

        public void PlayPopAnimation()
        {
            StopAllCoroutines();
            StartCoroutine(PopRoutine());
        }

        System.Collections.IEnumerator PopRoutine()
        {
            Vector3 start = transform.localScale;
            Vector3 peak = start * 1.18f;
            const float half = 0.08f;

            float t = 0f;
            while (t < half)
            {
                t += Time.deltaTime;
                transform.localScale = Vector3.Lerp(start, peak, t / half);
                yield return null;
            }
            t = 0f;
            while (t < half)
            {
                t += Time.deltaTime;
                transform.localScale = Vector3.Lerp(peak, start, t / half);
                yield return null;
            }
            transform.localScale = start;
        }

        void ConfigureObjectIcon(MergeObjectData data, Sprite objectSprite)
        {
            if (iconRenderer == null) return;

            if (objectSprite == null)
            {
                iconRenderer.sprite = null;
                iconRenderer.enabled = false;
                return;
            }

            iconRenderer.enabled = true;
            iconRenderer.sprite = objectSprite;
            iconRenderer.drawMode = SpriteDrawMode.Simple;
            iconRenderer.color = Color.white;
            iconRenderer.transform.localPosition = new Vector3(0f, 0.035f, 0f);

            float fill = Mathf.Clamp(data.spriteFillFactor, 0.45f, 1f);
            float scale = Mathf.Clamp((faceFillOfBlock * 0.92f) / fill, 0.86f, 1.28f);
            iconRenderer.transform.localScale = Vector3.one * scale;
        }

        void ConfigureValueLabel(MergeObjectData data, bool compact, Color textColor)
        {
            if (valueText == null) return;

            string label = MergEraStyle.MergeValueLabel(data);
            valueText.text = label;
            valueText.color = textColor;

            var rt = valueText.rectTransform;
            if (compact && !showValueWhenSpriteExists)
            {
                valueText.enabled = false;
                return;
            }

            valueText.enabled = true;
            if (compact)
            {
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(1f, 0.24f);
                rt.offsetMin = new Vector2(10f, 0f);
                rt.offsetMax = new Vector2(-10f, 1f);
                valueText.fontSize = Mathf.Min(22, FontSizeForLabel(label));
                valueText.resizeTextMaxSize = valueText.fontSize;
                valueText.resizeTextMinSize = Mathf.Max(12, valueText.fontSize - 8);
            }
            else
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(8f, 5f);
                rt.offsetMax = new Vector2(-8f, -5f);
                valueText.fontSize = FontSizeForLabel(label);
                valueText.resizeTextMaxSize = valueText.fontSize;
                valueText.resizeTextMinSize = Mathf.Max(20, valueText.fontSize - 18);
            }
        }

        static Sprite SpriteForData(MergeObjectData data)
        {
            if (data == null) return null;
            if (data.sprite != null) return data.sprite;

            EnsureFallbackSpritesLoaded();
            return fallbackSpritesByLevel.TryGetValue(data.level, out var sprite) ? sprite : null;
        }

        static void EnsureFallbackSpritesLoaded()
        {
            if (fallbackSpritesLoaded) return;
            fallbackSpritesLoaded = true;

            var sprites = Resources.LoadAll<Sprite>("MergEra/Objects");
            if (sprites == null) return;

            const string prefix = "MergeObject_";
            for (int i = 0; i < sprites.Length; i++)
            {
                var sprite = sprites[i];
                if (sprite == null || string.IsNullOrEmpty(sprite.name)) continue;
                if (!sprite.name.StartsWith(prefix) || sprite.name.Length < prefix.Length + 2) continue;
                if (!int.TryParse(sprite.name.Substring(prefix.Length, 2), out int level)) continue;
                if (!fallbackSpritesByLevel.ContainsKey(level)) fallbackSpritesByLevel[level] = sprite;
            }
        }

        SpriteRenderer EnsureChildRenderer(string childName)
        {
            var child = transform.Find(childName);
            if (child == null)
            {
                var go = new GameObject(childName);
                go.transform.SetParent(transform, false);
                child = go.transform;
            }

            var renderer = child.GetComponent<SpriteRenderer>();
            if (renderer == null) renderer = child.gameObject.AddComponent<SpriteRenderer>();
            return renderer;
        }

        void EnsureValueLabel()
        {
            var child = transform.Find("ValueCanvas");
            if (child == null)
            {
                var go = new GameObject("ValueCanvas", typeof(RectTransform));
                go.transform.SetParent(transform, false);
                child = go.transform;
            }

            valueCanvas = child.GetComponent<Canvas>();
            if (valueCanvas == null) valueCanvas = child.gameObject.AddComponent<Canvas>();
            valueCanvas.renderMode = RenderMode.WorldSpace;
            valueCanvas.overrideSorting = true;
            valueCanvas.pixelPerfect = false;

            var rt = child.GetComponent<RectTransform>();
            rt.localPosition = new Vector3(0f, 0.01f, 0f);
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one * 0.01f;
            rt.sizeDelta = new Vector2(100f, 100f);

            var labelChild = child.Find("ValueText");
            if (labelChild == null)
            {
                var labelGo = new GameObject("ValueText", typeof(RectTransform));
                labelGo.transform.SetParent(child, false);
                labelChild = labelGo.transform;
            }

            var labelRt = labelChild.GetComponent<RectTransform>();
            if (labelRt == null) labelRt = labelChild.gameObject.AddComponent<RectTransform>();
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = new Vector2(8f, 5f);
            labelRt.offsetMax = new Vector2(-8f, -5f);

            valueText = labelChild.GetComponent<Text>();
            if (valueText == null) valueText = labelChild.gameObject.AddComponent<Text>();
            valueText.font = TileFont();
            valueText.fontStyle = FontStyle.Bold;
            valueText.alignment = TextAnchor.MiddleCenter;
            valueText.horizontalOverflow = HorizontalWrapMode.Overflow;
            valueText.verticalOverflow = VerticalWrapMode.Overflow;
            valueText.resizeTextForBestFit = true;
            valueText.raycastTarget = false;

            var shadow = labelChild.GetComponent<Shadow>();
            if (shadow == null) shadow = labelChild.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.18f);
            shadow.effectDistance = new Vector2(0f, -1.8f);
        }

        static Font TileFont()
        {
            if (cachedTileFont != null) return cachedTileFont;
            cachedTileFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (cachedTileFont == null) cachedTileFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return cachedTileFont;
        }

        static int FontSizeForLabel(string label)
        {
            int length = string.IsNullOrEmpty(label) ? 1 : label.Length;
            if (length <= 2) return 48;
            if (length <= 4) return 40;
            if (length <= 5) return 34;
            return 30;
        }

        void ApplySorting(int order)
        {
            if (shadowRenderer != null) shadowRenderer.sortingOrder = order;
            if (spriteRenderer != null) spriteRenderer.sortingOrder = order + 1;
            if (faceRenderer != null) faceRenderer.sortingOrder = order + 2;
            if (iconRenderer != null) iconRenderer.sortingOrder = order + 3;
            if (shineRenderer != null) shineRenderer.sortingOrder = order + 4;
            if (valueCanvas != null) valueCanvas.sortingOrder = order + 5;
        }

        void ConfigureBlockCollider()
        {
            if (box == null) return;
            box.offset = Vector2.zero;
            box.size = Vector2.one * Mathf.Clamp(colliderVisibleScale, 0.65f, 1f);
            box.enabled = true;
        }

        void OnCollisionEnter2D(Collision2D col)
        {
            if (merging) return;

            // First contact promotes a controllable piece to "placed" and releases physics.
            if (IsControllable)
            {
                IsControllable = false;
                Release();
                IsPlaced = true;
                OnPlaced?.Invoke(this);
            }
            else if (!IsPlaced)
            {
                IsPlaced = true;
                OnPlaced?.Invoke(this);
            }

            var other = col.collider.GetComponent<MergeObject>();
            if (other == null || other.merging) return;
            if (other.IsPenalty || IsPenalty) return;
            if (other.IsBlocker || IsBlocker) return; // blockers never merge — they're cleared by nearby merges instead
            // Spawn-grace window: pre-placed puzzle tiles get a short cooldown so adjacent
            // same-tier neighbours don't immediately auto-merge before the player can act.
            if (Time.time < MergeCooldownUntil || Time.time < other.MergeCooldownUntil) return;
            if (other.Level != Level) return;

            // Deterministic ordering: the object with the smaller instance id triggers the merge.
            if (GetEntityId() > other.GetEntityId()) return;

            merging = true;
            other.merging = true;
            OnMergeRequested?.Invoke(this, other);
        }
    }
}
