using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace MergEra
{
    /// Reads pointer / touch input via the new Input System and surfaces high-level
    /// gestures: horizontal steering, down boost, up "Chaos Swap", swipe-on-placed,
    /// and double-tap-on-placed. The MergeGameManager wires these to game effects.
    public class TouchInputController : MonoBehaviour
    {
        [Header("Tuning")]
        [Tooltip("World units the active piece moves per pixel of horizontal pointer delta.")]
        public float horizontalSensitivity = 0.012f;
        [Tooltip("Downward boost force applied when the player swipes down on the active piece.")]
        public float downBoostForce = 28f;
        [Tooltip("Min vertical swipe speed (pixels/sec) to trigger down-boost or up-Chaos Swap.")]
        public float verticalSwipeSpeed = 1400f;
        [Tooltip("Cooldown between down-boost ticks while the player drags downward.")]
        public float downBoostInterval = 0.08f;
        [Tooltip("Seconds within which a second tap counts as a double tap.")]
        public float doubleTapWindow = 0.3f;
        [Tooltip("Min total swipe distance (pixels) on a placed object to push it sideways.")]
        public float pushSwipePixels = 60f;
        [Tooltip("Horizontal impulse applied to a placed object when pushed.")]
        public float pushImpulse = 6f;

        public MergeGameManager game;

        Camera cam;
        bool pressed;
        Vector2 pressStartScreen;
        Vector2 lastScreen;
        float pressStartTime;
        float lastDownBoostTime;
        MergeObject pressTarget;          // the placed object the press started on (null if empty space)
        bool consumedAsGesture;            // suppresses double-tap when a swipe gesture already fired

        readonly List<RaycastResult> uiRaycastResults = new List<RaycastResult>();

        // Double tap bookkeeping.
        float lastTapTime;
        Vector2 lastTapScreen;
        MergeObject lastTapTarget;

        // Puzzle-mode selection (only used when game.IsPuzzleMode is true).
        MergeObject puzzleSelected;

        void Awake()
        {
            cam = Camera.main;
        }

        void Update()
        {
            if (game == null) return;
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            Vector2 screen;
            bool isPressed = TryReadPointer(out screen);

            if (!pressed && isPressed && IsPointerOverUi(screen))
            {
                lastScreen = screen;
                return;
            }

            if (!pressed && isPressed) BeginPress(screen);
            else if (pressed && isPressed) ContinuePress(screen);
            else if (pressed && !isPressed) EndPress(lastScreen);
        }

        bool TryReadPointer(out Vector2 screen)
        {
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            {
                screen = Touchscreen.current.primaryTouch.position.ReadValue();
                return true;
            }
            if (Mouse.current != null && Mouse.current.leftButton.isPressed)
            {
                screen = Mouse.current.position.ReadValue();
                return true;
            }
            screen = lastScreen;
            return false;
        }

        bool IsPointerOverUi(Vector2 screen)
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null) return false;

            uiRaycastResults.Clear();
            var eventData = new PointerEventData(eventSystem) { position = screen };
            eventSystem.RaycastAll(eventData, uiRaycastResults);
            return uiRaycastResults.Count > 0;
        }

        void BeginPress(Vector2 screen)
        {
            pressed = true;
            pressStartScreen = screen;
            lastScreen = screen;
            pressStartTime = Time.time;
            lastDownBoostTime = 0f;
            consumedAsGesture = false;
            pressTarget = PickPlacedObject(screen);
        }

        void ContinuePress(Vector2 screen)
        {
            Vector2 delta = screen - lastScreen;
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector2 velocity = delta / dt;
            lastScreen = screen;

            var active = game.ActiveObject;

            // Up-swipe → Chaos Swap (only valid on the currently falling, unlocked piece).
            if (active != null && active.IsControllable && !active.ChaosLocked
                && velocity.y > verticalSwipeSpeed
                && Mathf.Abs(velocity.y) > Mathf.Abs(velocity.x) * 1.2f)
            {
                game.TriggerChaosSwap();
                consumedAsGesture = true;
                return;
            }

            // Down-swipe → accelerate fall (repeats while the player keeps dragging down).
            if (active != null && !active.IsPlaced && velocity.y < -verticalSwipeSpeed)
            {
                if (Time.time - lastDownBoostTime >= downBoostInterval)
                {
                    active.ApplyDownwardBoost(downBoostForce);
                    lastDownBoostTime = Time.time;
                    consumedAsGesture = true;
                }
            }

            // Horizontal drag → steer the active piece (works alongside down-boost = diagonal).
            if (active != null && active.IsControllable && !active.ChaosLocked && Mathf.Abs(delta.x) > 0.01f)
            {
                active.MoveHorizontal(delta.x * horizontalSensitivity);
                game.ClampActiveToPlayfield();
            }
        }

        void EndPress(Vector2 screen)
        {
            pressed = false;
            Vector2 totalDelta = screen - pressStartScreen;
            float totalDist = totalDelta.magnitude;
            float duration = Time.time - pressStartTime;

            // Swipe on a placed object → push it.
            if (pressTarget != null && totalDist >= pushSwipePixels)
            {
                Vector2 dir = totalDelta.normalized;
                game.PushPlacedObject(pressTarget, new Vector2(dir.x, 0f) * pushImpulse);
                consumedAsGesture = true;
            }

            // Hammer is armed → a single tap on a placed piece fires the upgrade and short-
            // circuits the double-tap destroy detection so the player can't accidentally do both.
            if (!consumedAsGesture && pressTarget != null && totalDist < 20f && duration < 0.3f
                && game.HammerArmed)
            {
                game.TryFireHammerOn(pressTarget);
                lastTapTime = 0f;
                lastTapTarget = null;
                consumedAsGesture = true;
            }

            // Puzzle mode: single-tap selects the tile, second tap on an adjacent same-tier
            // tile merges them. Tap on empty space deselects. Runs BEFORE the double-tap
            // destroy logic so puzzle taps don't accidentally arm a destroy.
            if (!consumedAsGesture && totalDist < 20f && duration < 0.3f && game.IsPuzzleMode)
            {
                // Normalize a destroyed-but-not-null selection reference (Unity null overload)
                // so the branches below don't accidentally call methods on a dead object.
                if (puzzleSelected == null) puzzleSelected = null;
                if (pressTarget == null)
                {
                    // Tap on empty space — clear any selection.
                    if (puzzleSelected != null) { puzzleSelected.SetSelected(false); puzzleSelected = null; }
                }
                else if (puzzleSelected == null)
                {
                    puzzleSelected = pressTarget;
                    puzzleSelected.SetSelected(true);
                }
                else if (puzzleSelected == pressTarget)
                {
                    // Tap same tile twice — deselect.
                    puzzleSelected.SetSelected(false);
                    puzzleSelected = null;
                }
                else
                {
                    // Tap a different tile — try to merge. On success the merge consumes
                    // both tiles; on failure switch selection to the new tile.
                    var a = puzzleSelected;
                    var b = pressTarget;
                    a.SetSelected(false);
                    puzzleSelected = null;
                    if (!game.TryTapMerge(a, b))
                    {
                        // Switch selection to the new tile so the player can keep exploring.
                        puzzleSelected = b;
                        b.SetSelected(true);
                    }
                }
                consumedAsGesture = true;
            }

            // Tap on placed object → double-tap detection for Destroy mechanic.
            if (!consumedAsGesture && pressTarget != null && totalDist < 20f && duration < 0.3f)
            {
                bool isDouble = (Time.time - lastTapTime) < doubleTapWindow
                                && lastTapTarget == pressTarget
                                && Vector2.Distance(lastTapScreen, screen) < 40f;
                if (isDouble)
                {
                    game.RequestDestroy(pressTarget);
                    lastTapTime = 0f;
                    lastTapTarget = null;
                }
                else
                {
                    lastTapTime = Time.time;
                    lastTapScreen = screen;
                    lastTapTarget = pressTarget;
                }
            }

            pressTarget = null;
        }

        MergeObject PickPlacedObject(Vector2 screenPos)
        {
            Vector3 world = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));
            world.z = 0f;
            var hit = Physics2D.OverlapPoint(world);
            if (hit == null) return null;
            var obj = hit.GetComponent<MergeObject>();
            if (obj == null || obj.IsControllable) return null;
            return obj;
        }
    }
}
