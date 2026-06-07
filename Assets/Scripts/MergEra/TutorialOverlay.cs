using UnityEngine;
using UnityEngine.UI;

namespace MergEra
{
    /// First-run onboarding. Paginated cards explaining each gesture and the goal.
    /// Pauses the game while open (Time.timeScale = 0), persists "shown" flag in PlayerProfile.
    public class TutorialOverlay : MonoBehaviour
    {
        public PlayerProfile profile;

        [System.Serializable]
        public class Page
        {
            public string title;
            public string body;
            public string iconGlyph; // simple single-character glyph used in lieu of icon art
            public Color iconColor = Color.white;
        }

        Page[] pages;

        Canvas canvas;
        GameObject root;
        Font font;

        Text titleText;
        Text bodyText;
        Text iconText;
        Image iconBg;
        Text progressText;
        Button nextButton;
        Text nextLabel;
        GameObject[] pageDots;

        int currentPage;
        float resumeTimeScale = 1f;
        bool isOpen;

        void Awake()
        {
            EnsureBuilt();
            if (root != null) root.SetActive(false);
        }

        void EnsureBuilt()
        {
            if (root != null && pages != null) return;
            if (profile == null) profile = PlayerProfile.Instance != null ? PlayerProfile.Instance : FindAnyObjectByType<PlayerProfile>();
            if (pages == null) BuildPages();
            if (canvas == null) BuildCanvas();
            if (root == null) BuildLayout();
        }

        void BuildPages()
        {
            pages = new[]
            {
                new Page {
                    title = MergEraLocale.Get("tutorial.page1_title"),
                    body = MergEraLocale.Get("tutorial.page1_body"),
                    iconGlyph = "*",
                    iconColor = MergEraStyle.Gold,
                },
                new Page {
                    title = MergEraLocale.Get("tutorial.page2_title"),
                    body = MergEraLocale.Get("tutorial.page2_body"),
                    iconGlyph = "<>",
                    iconColor = MergEraStyle.Primary,
                },
                new Page {
                    title = MergEraLocale.Get("tutorial.page3_title"),
                    body = MergEraLocale.Get("tutorial.page3_body"),
                    iconGlyph = "v",
                    iconColor = MergEraStyle.XpFill,
                },
                new Page {
                    title = MergEraLocale.Get("tutorial.page4_title"),
                    body = MergEraLocale.Get("tutorial.page4_body"),
                    iconGlyph = "^",
                    iconColor = MergEraStyle.Accent,
                },
                new Page {
                    title = MergEraLocale.Get("tutorial.page5_title"),
                    body = MergEraLocale.Get("tutorial.page5_body"),
                    iconGlyph = "x",
                    iconColor = MergEraStyle.Danger,
                },
                new Page {
                    title = MergEraLocale.Get("tutorial.page6_title"),
                    body = MergEraLocale.Get("tutorial.page6_body"),
                    iconGlyph = "!",
                    iconColor = MergEraStyle.Warning,
                },
            };
        }

        public void Show()
        {
            EnsureBuilt();
            if (!isOpen)
            {
                resumeTimeScale = Time.timeScale == 0f ? 1f : Time.timeScale;
                Time.timeScale = 0f;
                isOpen = true;
            }
            if (root != null) root.SetActive(true);
            currentPage = 0;
            RefreshPage();
        }

        public void Hide()
        {
            bool wasOpen = isOpen;
            if (isOpen)
            {
                Time.timeScale = resumeTimeScale;
                isOpen = false;
            }
            if (root != null) root.SetActive(false);
            if (wasOpen && profile != null) profile.MarkTutorialShown();
        }

        void OnNextClicked()
        {
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            currentPage++;
            if (currentPage >= pages.Length) { Hide(); return; }
            RefreshPage();
        }

        void OnSkipClicked()
        {
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            Hide();
        }

        void RefreshPage()
        {
            var page = pages[currentPage];
            if (titleText != null) titleText.text = page.title;
            if (bodyText != null) bodyText.text = page.body;
            if (iconText != null) iconText.text = page.iconGlyph;
            if (iconBg != null) iconBg.color = MergEraStyle.Lerp(page.iconColor, Color.black, 0.35f);
            if (progressText != null) progressText.text = $"{currentPage + 1} / {pages.Length}";
            if (nextLabel != null) nextLabel.text = MergEraLocale.Get((currentPage == pages.Length - 1) ? "tutorial.got_it" : "tutorial.next");

            // Update page-dot tints.
            if (pageDots != null)
            {
                for (int i = 0; i < pageDots.Length; i++)
                {
                    var img = pageDots[i].GetComponent<Image>();
                    if (img != null) img.color = i == currentPage ? MergEraStyle.TextPrimary : MergEraStyle.TextMuted.With(0.5f);
                }
            }
        }

        // ===== UI build =====

        void BuildCanvas()
        {
            var canvasGO = new GameObject("TutorialOverlayCanvas");
            canvasGO.transform.SetParent(transform, false);
            canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1300; // top of stack — above game-over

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

            // Backdrop.
            var backdrop = new GameObject("Backdrop");
            backdrop.transform.SetParent(root.transform, false);
            var bdRt = backdrop.AddComponent<RectTransform>();
            bdRt.anchorMin = Vector2.zero;
            bdRt.anchorMax = Vector2.one;
            bdRt.offsetMin = Vector2.zero;
            bdRt.offsetMax = Vector2.zero;
            var bdImg = backdrop.AddComponent<Image>();
            bdImg.sprite = MergeSprites.Square;
            bdImg.color = new Color(0.30f, 0.16f, 0.08f, 0.58f);

            // Card.
            var card = new GameObject("Card");
            card.transform.SetParent(root.transform, false);
            var cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(900, 1400);
            cardRt.anchoredPosition = Vector2.zero;
            var cardBg = MergEraStyle.SetRoundedBg(card, MergEraStyle.CornerCard, MergEraStyle.BgSurface);
            MergEraStyle.AddShadow(cardBg, 0.24f, -8f);
            card.AddComponent<UIPopIn>();

            // Skip (top right).
            var skipBtn = MakeButton(card.transform, "SkipBtn", MergEraLocale.Get("tutorial.skip"),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-30, -30), new Vector2(160, 80), 30,
                MergEraStyle.BgElevated, OnSkipClicked);

            // Progress label (1 / 6).
            progressText = MakeText(card.transform, "Progress", "1 / 6",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40, -60), TextAnchor.UpperLeft, 28, new Vector2(200, 50));
            progressText.color = MergEraStyle.TextMuted;

            // Icon badge.
            var iconGo = new GameObject("IconBadge");
            iconGo.transform.SetParent(card.transform, false);
            var iconRt = iconGo.AddComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 1f);
            iconRt.anchorMax = new Vector2(0.5f, 1f);
            iconRt.pivot = new Vector2(0.5f, 1f);
            iconRt.anchoredPosition = new Vector2(0, -180);
            iconRt.sizeDelta = new Vector2(280, 280);
            iconBg = MergEraStyle.SetRoundedBg(iconGo, 80, MergEraStyle.BgElevated);

            iconText = MakeText(iconGo.transform, "Glyph", "*",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, TextAnchor.MiddleCenter, 140, new Vector2(280, 280));
            iconText.color = MergEraStyle.TextPrimary;
            iconText.fontStyle = FontStyle.Bold;

            // Title.
            titleText = MakeText(card.transform, "Title", "Welcome",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -500), TextAnchor.UpperCenter, 52, new Vector2(800, 90));
            titleText.color = MergEraStyle.TextPrimary;
            titleText.fontStyle = FontStyle.Bold;

            // Body.
            bodyText = MakeText(card.transform, "Body", "",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -620), TextAnchor.UpperCenter, 32, new Vector2(780, 400));
            bodyText.color = MergEraStyle.TextSecondary;

            // Page dots row.
            pageDots = new GameObject[pages.Length];
            float dotSpacing = 28f;
            float totalWidth = (pages.Length - 1) * dotSpacing;
            for (int i = 0; i < pages.Length; i++)
            {
                var dot = new GameObject($"Dot_{i}");
                dot.transform.SetParent(card.transform, false);
                var drt = dot.AddComponent<RectTransform>();
                drt.anchorMin = new Vector2(0.5f, 0f);
                drt.anchorMax = new Vector2(0.5f, 0f);
                drt.pivot = new Vector2(0.5f, 0.5f);
                drt.sizeDelta = new Vector2(14, 14);
                drt.anchoredPosition = new Vector2(-totalWidth * 0.5f + i * dotSpacing, 300);
                var img = dot.AddComponent<Image>();
                img.sprite = MergeSprites.Circle;
                img.color = MergEraStyle.TextMuted.With(0.5f);
                pageDots[i] = dot;
            }

            // Next button (primary, bottom).
            nextButton = MakeButton(card.transform, "NextBtn", MergEraLocale.Get("tutorial.next"),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 130), new Vector2(720, 150), 48,
                MergEraStyle.Primary, OnNextClicked);
            nextLabel = nextButton.GetComponentInChildren<Text>();
        }

        Text MakeText(Transform parent, string name, string content,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, TextAnchor align, int size, Vector2 sizeDelta)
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
            t.color = MergEraStyle.TextPrimary;
            t.alignment = align;
            MergEraStyle.FitText(t, Mathf.Max(14, size - 16), wrap: true);
            t.raycastTarget = false;
            return t;
        }

        Button MakeButton(Transform parent, string name, string label,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, Vector2 sizeDelta, int fontSize, Color bgColor,
            UnityEngine.Events.UnityAction onClick)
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
            MergEraStyle.AddShadow(bg, 0.20f, -4f);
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
            var t = labelGo.AddComponent<Text>();
            t.text = label;
            t.font = font;
            t.fontSize = fontSize;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = MergEraStyle.ButtonText(bgColor);
            MergEraStyle.FitText(t, Mathf.Max(16, fontSize - 18));
            t.raycastTarget = false;
            return btn;
        }
    }
}
