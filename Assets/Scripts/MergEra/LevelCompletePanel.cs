using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MergEra
{
    public class LevelCompletePanel : MonoBehaviour
    {
        public MergeGameManager game;
        public PlayerProfile profile;
        public LevelMapPanel levelMapPanel;

        Canvas canvas;
        GameObject root;
        Font font;

        Text titleText;
        Text subtitleText;
        Text goalText;
        Text scoreText;
        Text rewardText;
        Text nextButtonLabel;

        Image[] starSlots = new Image[3];
        Image rewardIcon;
        Image trophyIcon;
        UIConfetti confetti;
        Coroutine revealRoutine;
        Coroutine scoreTickRoutine;
        Coroutine coinTickRoutine;

        bool isOpen;
        float resumeTimeScale = 1f;

        void Start()
        {
            if (game == null) game = FindAnyObjectByType<MergeGameManager>();
            if (profile == null) profile = PlayerProfile.Instance != null ? PlayerProfile.Instance : FindAnyObjectByType<PlayerProfile>();

            BuildCanvas();
            BuildLayout();
            Hide();

            if (game != null)
            {
                game.OnLevelComplete += Show;
                game.OnRestart += Hide;
            }
        }

        void OnDestroy()
        {
            if (game != null)
            {
                game.OnLevelComplete -= Show;
                game.OnRestart -= Hide;
            }
        }

        public void Show()
        {
            if (!isOpen)
            {
                resumeTimeScale = Time.timeScale == 0f ? 1f : Time.timeScale;
                Time.timeScale = 0f;
                isOpen = true;
            }
            if (root != null) root.SetActive(true);
            Refresh();
        }

        public void Hide()
        {
            if (isOpen)
            {
                Time.timeScale = resumeTimeScale;
                isOpen = false;
            }
            if (root != null) root.SetActive(false);
        }

        void Refresh()
        {
            var challenge = game != null ? game.CurrentChallenge : null;
            int levelNumber = challenge != null ? challenge.levelNumber : 1;
            bool hasNext = levelNumber < MergEraLevelCatalog.MaxLevel;

            if (titleText != null) titleText.text = MergEraLocale.Format("level_complete.title_format", levelNumber);
            if (subtitleText != null) subtitleText.text = challenge != null ? challenge.title : MergEraLocale.Get("level_complete.challenge_done");
            if (goalText != null) goalText.text = challenge != null ? challenge.ShortGoalText() : "";

            int earnedStars = game != null ? game.LastCompletedStars : 1;
            int finalScore = game != null ? game.score : 0;
            int coins = game != null ? game.LastCompletedCoinReward : 0;

            // Stars and counters start at zero — coroutines animate them up.
            ResetStars();
            if (scoreText != null) scoreText.text = MergEraLocale.Get("level_complete.score_zero");
            if (rewardText != null) rewardText.text = coins > 0 ? MergEraLocale.Get("level_complete.coins_anim_zero") : MergEraLocale.Get("level_complete.best_claimed");

            if (revealRoutine != null) StopCoroutine(revealRoutine);
            revealRoutine = StartCoroutine(RevealRoutine(earnedStars, finalScore, coins));

            if (nextButtonLabel != null) nextButtonLabel.text = MergEraLocale.Get(hasNext ? "level_complete.next_level" : "level_complete.replay");
        }

        void ResetStars()
        {
            for (int i = 0; i < starSlots.Length; i++)
            {
                if (starSlots[i] == null) continue;
                starSlots[i].sprite = MergEraUIArt.StarEmpty != null ? MergEraUIArt.StarEmpty : MergeSprites.Star;
                starSlots[i].color = MergEraUIArt.StarEmpty != null ? Color.white : MergEraStyle.TextMuted.With(0.35f);
                starSlots[i].transform.localScale = Vector3.one;
            }
        }

        IEnumerator RevealRoutine(int earnedStars, int finalScore, int coinReward)
        {
            yield return new WaitForSecondsRealtime(0.25f);

            // Reveal each star slot in sequence; gold ones pop in with a chime, empty ones
            // stay grey.
            for (int i = 0; i < starSlots.Length; i++)
            {
                var slot = starSlots[i];
                if (slot == null) continue;
                bool earned = i < earnedStars;
                if (earned)
                {
                    slot.sprite = MergEraUIArt.StarFilled != null ? MergEraUIArt.StarFilled : MergeSprites.Star;
                    slot.color = MergEraUIArt.StarFilled != null ? Color.white : MergEraStyle.Gold;
                    if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayCoin();
                    yield return StartCoroutine(PopScale(slot.transform, 1.5f, 1f, 0.22f));
                }
                else
                {
                    slot.sprite = MergEraUIArt.StarEmpty != null ? MergEraUIArt.StarEmpty : MergeSprites.Star;
                    slot.color = MergEraUIArt.StarEmpty != null ? Color.white : MergEraStyle.TextMuted.With(0.4f);
                }
                yield return new WaitForSecondsRealtime(0.18f);
            }

            // Tick the score upward in parallel with the coin counter.
            if (scoreTickRoutine != null) StopCoroutine(scoreTickRoutine);
            scoreTickRoutine = StartCoroutine(TickValue(0, finalScore, 0.55f,
                v => { if (scoreText != null) scoreText.text = MergEraLocale.Format("level_complete.score_format", v); }));

            if (coinReward > 0)
            {
                yield return new WaitForSecondsRealtime(0.15f);
                if (coinTickRoutine != null) StopCoroutine(coinTickRoutine);
                coinTickRoutine = StartCoroutine(TickValue(0, coinReward, 0.7f,
                    v => { if (rewardText != null) rewardText.text = MergEraLocale.Format("level_complete.coins_anim_format", v); }));
            }

            // Big celebration on a perfect run.
            if (earnedStars >= 3 && confetti != null)
            {
                yield return new WaitForSecondsRealtime(0.1f);
                confetti.Burst(MergEraStyle.Gold);
            }
        }

        IEnumerator PopScale(Transform t, float peak, float settle, float duration)
        {
            if (t == null) yield break;
            float half = duration * 0.5f;
            float elapsed = 0f;
            // Scale up to peak.
            while (elapsed < half && t != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(elapsed / half);
                t.localScale = Vector3.LerpUnclamped(Vector3.zero, Vector3.one * peak, k);
                yield return null;
            }
            elapsed = 0f;
            // Settle back to 1.
            while (elapsed < half && t != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(elapsed / half);
                t.localScale = Vector3.LerpUnclamped(Vector3.one * peak, Vector3.one * settle, k);
                yield return null;
            }
            if (t != null) t.localScale = Vector3.one * settle;
        }

        IEnumerator TickValue(int from, int to, float duration, System.Action<int> setter)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                int v = Mathf.RoundToInt(Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration)));
                setter?.Invoke(v);
                yield return null;
            }
            setter?.Invoke(to);
        }

        void OnNext()
        {
            Hide();
            if (game == null) return;
            if (game.CurrentChallengeLevel >= MergEraLevelCatalog.MaxLevel) game.RestartGame();
            else game.StartNextChallenge();
        }

        void OnReplay()
        {
            Hide();
            if (game != null) game.RestartGame();
        }

        void OnMap()
        {
            Hide();
            if (levelMapPanel == null) levelMapPanel = FindAnyObjectByType<LevelMapPanel>();
            if (levelMapPanel != null) levelMapPanel.Show();
        }

        void BuildCanvas()
        {
            var canvasGO = new GameObject("LevelCompleteCanvas");
            canvasGO.transform.SetParent(transform, false);
            canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1250;

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();

            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        void BuildLayout()
        {
            root = new GameObject("Root");
            root.transform.SetParent(canvas.transform, false);
            var rootRt = root.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            var backdrop = new GameObject("Backdrop");
            backdrop.transform.SetParent(root.transform, false);
            var bdRt = backdrop.AddComponent<RectTransform>();
            bdRt.anchorMin = Vector2.zero;
            bdRt.anchorMax = Vector2.one;
            bdRt.offsetMin = Vector2.zero;
            bdRt.offsetMax = Vector2.zero;
            var bdImg = backdrop.AddComponent<Image>();
            bdImg.sprite = MergEraUIArt.LevelCompleteBackdrop != null ? MergEraUIArt.LevelCompleteBackdrop : MergeSprites.Square;
            bdImg.color = MergEraUIArt.LevelCompleteBackdrop != null ? Color.white : new Color(0.24f, 0.14f, 0.07f, 0.55f);
            bdImg.preserveAspect = false;

            var dim = new GameObject("BackdropDim");
            dim.transform.SetParent(backdrop.transform, false);
            var dimRt = dim.AddComponent<RectTransform>();
            dimRt.anchorMin = Vector2.zero;
            dimRt.anchorMax = Vector2.one;
            dimRt.offsetMin = Vector2.zero;
            dimRt.offsetMax = Vector2.zero;
            var dimImg = dim.AddComponent<Image>();
            dimImg.sprite = MergeSprites.Square;
            dimImg.color = new Color(0f, 0f, 0f, 0.22f);
            dimImg.raycastTarget = false;

            var card = new GameObject("Card");
            card.transform.SetParent(root.transform, false);
            var cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(900, 1050);
            cardRt.anchoredPosition = Vector2.zero;
            var cardBg = card.AddComponent<Image>();
            cardBg.sprite = MergEraUIArt.DragonCard != null ? MergEraUIArt.DragonCard : MergeSprites.RoundedRect(MergEraStyle.CornerCard);
            cardBg.color = Color.white;
            cardBg.preserveAspect = false;
            if (MergEraUIArt.DragonCard == null)
            {
                cardBg.type = Image.Type.Sliced;
                cardBg.color = MergEraStyle.BgSurface;
            }
            MergEraStyle.AddShadow(cardBg, 0.25f, -8f);
            card.AddComponent<UIPopIn>();

            trophyIcon = MakeImage(card.transform, "TrophyIcon",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -58), new Vector2(120, 120),
                MergEraUIArt.Trophy != null ? MergEraUIArt.Trophy : MergeSprites.Star);
            trophyIcon.color = Color.white;

            titleText = MakeText(card.transform, "Title", MergEraLocale.Get("level_complete.title").ToUpperInvariant(),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -160), TextAnchor.UpperCenter, 62, new Vector2(820, 82), MergEraStyle.SuccessDark);

            subtitleText = MakeText(card.transform, "Subtitle", "First Hatch",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -248), TextAnchor.UpperCenter, 40, new Vector2(820, 64), MergEraStyle.TextPrimary);
            subtitleText.fontStyle = FontStyle.Bold;

            goalText = MakeText(card.transform, "Goal", "Make 8 x1",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -330), TextAnchor.UpperCenter, 32, new Vector2(820, 54), MergEraStyle.TextSecondary);

            // Three large star slots arranged in a row. Filled in by the reveal coroutine.
            float starSize = 110f;
            float starGap = 40f;
            float totalWidth = 3 * starSize + 2 * starGap;
            for (int i = 0; i < 3; i++)
            {
                var slot = new GameObject($"Star_{i}");
                slot.transform.SetParent(card.transform, false);
                var rt = slot.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                float x = -totalWidth * 0.5f + starSize * 0.5f + i * (starSize + starGap);
                // Middle star sits slightly higher for that classic Candy Crush "podium" look.
                float yOffset = (i == 1) ? -20f : 0f;
                rt.anchoredPosition = new Vector2(x, -440f + yOffset);
                rt.sizeDelta = new Vector2(starSize, starSize);
                var img = slot.AddComponent<Image>();
                img.sprite = MergEraUIArt.StarEmpty != null ? MergEraUIArt.StarEmpty : MergeSprites.Star;
                img.color = MergEraUIArt.StarEmpty != null ? Color.white : MergEraStyle.TextMuted.With(0.35f);
                img.preserveAspect = true;
                img.raycastTarget = false;
                starSlots[i] = img;
            }

            // Full-screen confetti host (in front of the card) so 3-star bursts spray over the panel.
            var confettiGo = new GameObject("ConfettiHost");
            confettiGo.transform.SetParent(root.transform, false);
            var confRt = confettiGo.AddComponent<RectTransform>();
            confRt.anchorMin = new Vector2(0.5f, 0.5f);
            confRt.anchorMax = new Vector2(0.5f, 0.5f);
            confRt.pivot = new Vector2(0.5f, 0.5f);
            confRt.anchoredPosition = Vector2.zero;
            confRt.sizeDelta = new Vector2(20f, 20f);
            confetti = confettiGo.AddComponent<UIConfetti>();

            scoreText = MakeText(card.transform, "Score", MergEraLocale.Get("level_complete.score_zero"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -585), TextAnchor.UpperCenter, 48, new Vector2(820, 70), MergEraStyle.TextPrimary);
            scoreText.fontStyle = FontStyle.Bold;

            rewardIcon = MakeImage(card.transform, "RewardCoin",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(1f, 1f),
                new Vector2(-126, -676), new Vector2(54, 54),
                MergEraUIArt.Coin != null ? MergEraUIArt.Coin : MergeSprites.Circle);
            rewardIcon.color = MergEraUIArt.Coin != null ? Color.white : MergEraStyle.Gold;

            rewardText = MakeText(card.transform, "Reward", MergEraLocale.Get("level_complete.coins_anim_zero"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(22, -676), TextAnchor.UpperCenter, 34, new Vector2(620, 64), MergEraStyle.Gold);
            rewardText.fontStyle = FontStyle.Bold;

            MakeButton(card.transform, "NextButton", MergEraLocale.Get("level_complete.next_level"),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 230), new Vector2(740, 135), 48,
                MergEraStyle.Success, OnNext, out nextButtonLabel);

            MakeButton(card.transform, "ReplayButton", MergEraLocale.Get("level_complete.replay"),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(1f, 0f),
                new Vector2(-15, 80), new Vector2(355, 120), 40,
                MergEraStyle.BgElevated, OnReplay, out _);

            MakeButton(card.transform, "MapButton", MergEraLocale.Get("level_complete.map"),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f),
                new Vector2(15, 80), new Vector2(355, 120), 40,
                MergEraStyle.Warning, OnMap, out _);
        }

        Image MakeImage(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, Vector2 sizeDelta, Sprite sprite)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        static string StarsLabel(int stars)
        {
            int clamped = Mathf.Clamp(stars, 1, 3);
            if (clamped == 1) return "★☆☆";
            if (clamped == 2) return "★★☆";
            return "★★★";
        }

        Text MakeText(Transform parent, string name, string content,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, TextAnchor align, int size, Vector2 sizeDelta, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            var t = go.AddComponent<Text>();
            t.text = content;
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            MergEraStyle.FitText(t, Mathf.Max(14, size - 16));
            t.raycastTarget = false;
            return t;
        }

        Button MakeButton(Transform parent, string name, string label,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, Vector2 sizeDelta, int fontSize, Color bgColor,
            UnityEngine.Events.UnityAction onClick, out Text labelText)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            var bg = MergEraStyle.SetRoundedBg(go, MergEraStyle.CornerButton, bgColor);
            MergEraStyle.AddShadow(bg, 0.22f, -5f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(onClick);
            MergEraStyle.StyleButton(btn, bgColor);
            go.AddComponent<UIButtonPress>();

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);
            var labelRt = labelGo.AddComponent<RectTransform>();
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = Vector2.zero;
            labelRt.offsetMax = Vector2.zero;

            labelText = labelGo.AddComponent<Text>();
            labelText.text = label;
            labelText.font = font;
            labelText.fontSize = fontSize;
            labelText.fontStyle = FontStyle.Bold;
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.color = MergEraStyle.ButtonText(bgColor);
            labelText.raycastTarget = false;
            MergEraStyle.FitText(labelText, Mathf.Max(16, fontSize - 18));
            return btn;
        }
    }
}
