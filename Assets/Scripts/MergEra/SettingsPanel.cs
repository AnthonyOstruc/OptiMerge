using UnityEngine;
using UnityEngine.UI;

namespace MergEra
{
    /// Pause menu and settings. Pauses Time.timeScale to 0 while open so the falling
    /// piece stops mid-air. Exposes mute toggle, reset profile, version label, and Resume.
    public class SettingsPanel : ModalPanel
    {
        public PlayerProfile profile;
        public ConfirmDialog confirmDialog;
        public TutorialOverlay tutorial;
        public DailyQuestPanel dailyQuestPanel;
        public AchievementsPanel achievementsPanel;
        public ProfileBackupPanel profileBackupPanel;

        public string version = "0.1.0";

        Image muteCheckbox;
        Text muteCheckmark;
        Text languageButtonLabel;

        void Start()
        {
            if (profile == null) profile = PlayerProfile.Instance != null ? PlayerProfile.Instance : FindAnyObjectByType<PlayerProfile>();
            if (confirmDialog == null) confirmDialog = FindAnyObjectByType<ConfirmDialog>();
            InitializeModal("SettingsPanelCanvas", 1180);
        }

        protected override void OnShow() => RefreshMuteVisual();

        void OnResume()
        {
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            Hide();
        }

        void OnToggleMute()
        {
            if (MergEraAudio.Instance == null) return;
            MergEraAudio.Instance.ToggleMute();
            if (!MergEraAudio.Instance.Muted) MergEraAudio.Instance.PlayClick();
            RefreshMuteVisual();
        }

        void OnResetProfile()
        {
            if (confirmDialog == null)
            {
                ResetProfileNow();
                return;
            }
            confirmDialog.Show(
                title: MergEraLocale.Get("settings.reset_confirm_title"),
                message: MergEraLocale.Get("settings.reset_confirm_body"),
                confirmLabel: MergEraLocale.Get("settings.reset_confirm_yes"),
                cancelLabel: MergEraLocale.Get("settings.reset_confirm_no"),
                onConfirm: ResetProfileNow);
        }

        void ResetProfileNow()
        {
            if (profile != null) profile.ResetProfile();
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            Hide();
        }

        void RefreshMuteVisual()
        {
            bool muted = MergEraAudio.Instance != null && MergEraAudio.Instance.Muted;
            if (muteCheckmark != null) muteCheckmark.text = muted ? "OFF" : "ON";
            if (muteCheckbox != null) muteCheckbox.color = muted
                ? new Color(0.40f, 0.40f, 0.45f)
                : new Color(0.30f, 0.65f, 0.40f);
        }

        protected override void BuildLayout()
        {
            MergEraUI.BuildBackdrop(root.transform, new Color(0.30f, 0.16f, 0.08f, 0.56f));

            var card = new GameObject("Card");
            card.transform.SetParent(root.transform, false);
            var cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(900, 1240);
            cardRt.anchoredPosition = Vector2.zero;
            var cardBg = card.AddComponent<Image>();
            cardBg.sprite = MergEraUIArt.DragonCardTall != null ? MergEraUIArt.DragonCardTall : MergeSprites.RoundedRect(MergEraStyle.CornerCard);
            cardBg.color = MergEraUIArt.DragonCardTall != null ? Color.white : MergEraStyle.BgSurface;
            cardBg.preserveAspect = false;
            if (MergEraUIArt.DragonCardTall == null)
                cardBg.type = Image.Type.Sliced;
            MergEraStyle.AddShadow(cardBg, 0.24f, -8f);
            card.AddComponent<UIPopIn>();

            MakeIcon(card.transform, "PauseIcon", MergEraUIArt.Pause,
                new Vector2(0.5f, 1f), new Vector2(-305f, -66f), new Vector2(90f, 90f));

            MakeLabel(card.transform, "Title", MergEraLocale.Get("hud.paused").ToUpperInvariant(),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f),
                new Vector2(-235f, -46f), TextAnchor.UpperLeft, 68, new Vector2(520, 82));

            MakeLabel(card.transform, "Subtitle", MergEraLocale.Get("settings.title"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f),
                new Vector2(-232f, -122f), TextAnchor.UpperLeft, 28, new Vector2(520, 44))
                .color = MergEraStyle.TextMuted;

            BuildStatusStrip(card.transform);

            BuildActionGrid(card.transform);
        }

        void BuildStatusStrip(Transform parent)
        {
            var strip = new GameObject("StatusStrip");
            strip.transform.SetParent(parent, false);
            var rt = strip.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -205f);
            rt.sizeDelta = new Vector2(760f, 104f);
            var bg = MergEraStyle.SetRoundedBg(strip, MergEraStyle.CornerButton, MergEraStyle.BgElevated.With(0.84f));
            bg.raycastTarget = false;
            MergEraStyle.AddShadow(bg, 0.12f, -3f);

            MakeIcon(strip.transform, "SoundIcon", MergEraUIArt.Sound,
                new Vector2(0f, 0.5f), new Vector2(34f, 0f), new Vector2(58f, 58f), new Vector2(0f, 0.5f));

            var sfx = MakeLabel(strip.transform, "SfxLabel", MergEraLocale.Get("settings.sfx"),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(108f, 13f), TextAnchor.MiddleLeft, 28, new Vector2(180f, 40f));
            sfx.fontStyle = FontStyle.Bold;

            var versionLabel = MakeLabel(strip.transform, "Version", $"{MergEraLocale.Get("settings.version")} {version}",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(108f, -26f), TextAnchor.MiddleLeft, 21, new Vector2(240f, 32f));
            versionLabel.color = MergEraStyle.TextMuted;

            var toggle = new GameObject("SfxToggle");
            toggle.transform.SetParent(strip.transform, false);
            var toggleRt = toggle.AddComponent<RectTransform>();
            toggleRt.anchorMin = new Vector2(1f, 0.5f);
            toggleRt.anchorMax = new Vector2(1f, 0.5f);
            toggleRt.pivot = new Vector2(1f, 0.5f);
            toggleRt.anchoredPosition = new Vector2(-28f, 0f);
            toggleRt.sizeDelta = new Vector2(156f, 60f);
            muteCheckbox = MergEraStyle.SetRoundedBg(toggle, MergEraStyle.CornerPill, MergEraStyle.Success);
            var btn = toggle.AddComponent<Button>();
            btn.targetGraphic = muteCheckbox;
            btn.onClick.AddListener(OnToggleMute);
            toggle.AddComponent<UIButtonPress>();

            muteCheckmark = MakeLabel(toggle.transform, "State", "ON",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, TextAnchor.MiddleCenter, 26, Vector2.zero);
            muteCheckmark.color = Color.white;
            muteCheckmark.fontStyle = FontStyle.Bold;
        }

        void BuildActionGrid(Transform parent)
        {
            BuildActionButton(parent, "QuestsBtn", MergEraLocale.Get("settings.daily_quests"),
                MergEraUIArt.Quest, new Vector2(-190f, -395f), new Vector2(360f, 118f),
                MergEraStyle.Gold, OnDailyQuests);

            BuildActionButton(parent, "AchievementsBtn", MergEraLocale.Get("settings.achievements"),
                MergEraUIArt.Achievement, new Vector2(190f, -395f), new Vector2(360f, 118f),
                MergEraStyle.Primary, OnAchievements);

            BuildActionButton(parent, "BackupBtn", MergEraLocale.Get("settings.backup"),
                MergEraUIArt.Backup, new Vector2(-190f, -535f), new Vector2(360f, 118f),
                MergEraStyle.Accent, OnBackupProfile);

            BuildActionButton(parent, "HowToPlayBtn", MergEraLocale.Get("settings.how_to_play"),
                MergEraUIArt.Help, new Vector2(190f, -535f), new Vector2(360f, 118f),
                MergEraStyle.PrimaryDark, OnHowToPlay);

            languageButtonLabel = BuildActionButton(parent, "LanguageBtn", LanguageButtonText(),
                MergEraUIArt.Language, new Vector2(0f, -675f), new Vector2(740f, 112f),
                MergEraStyle.Primary, OnToggleLanguage);

            BuildActionButton(parent, "ResetBtn", MergEraLocale.Get("settings.reset"),
                MergEraUIArt.Reset, new Vector2(0f, -825f), new Vector2(740f, 104f),
                MergEraStyle.DangerDark, OnResetProfile, danger: true);

            BuildPrimaryResume(parent);
        }

        Text BuildActionButton(Transform parent, string name, string label, Sprite iconSprite,
            Vector2 anchoredPos, Vector2 size, Color accent, UnityEngine.Events.UnityAction onClick, bool danger = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Color bgColor = danger
                ? MergEraStyle.Lerp(MergEraStyle.DangerDark, Color.black, 0.12f)
                : MergEraStyle.BgElevated.With(0.92f);
            var bg = MergEraStyle.SetRoundedBg(go, MergEraStyle.CornerButton, bgColor);
            bg.raycastTarget = true;
            MergEraStyle.AddShadow(bg, 0.14f, -4f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(onClick);
            MergEraStyle.StyleButton(btn, bgColor);
            go.AddComponent<UIButtonPress>();

            var stripe = new GameObject("Accent");
            stripe.transform.SetParent(go.transform, false);
            var stripeRt = stripe.AddComponent<RectTransform>();
            stripeRt.anchorMin = new Vector2(0f, 0f);
            stripeRt.anchorMax = new Vector2(0f, 1f);
            stripeRt.pivot = new Vector2(0f, 0.5f);
            stripeRt.offsetMin = new Vector2(0f, 0f);
            stripeRt.offsetMax = new Vector2(12f, 0f);
            var stripeImg = MergEraStyle.SetRoundedBg(stripe, MergEraStyle.CornerSmall, accent);
            stripeImg.raycastTarget = false;

            var iconTile = new GameObject("IconTile");
            iconTile.transform.SetParent(go.transform, false);
            var iconTileRt = iconTile.AddComponent<RectTransform>();
            iconTileRt.anchorMin = new Vector2(0f, 0.5f);
            iconTileRt.anchorMax = new Vector2(0f, 0.5f);
            iconTileRt.pivot = new Vector2(0.5f, 0.5f);
            iconTileRt.anchoredPosition = new Vector2(66f, 0f);
            iconTileRt.sizeDelta = new Vector2(76f, 76f);
            var iconBg = MergEraStyle.SetRoundedBg(iconTile, MergEraStyle.CornerSmall, accent.With(danger ? 0.20f : 0.16f));
            iconBg.raycastTarget = false;

            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(iconTile.transform, false);
            var iconRt = iconGo.AddComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = new Vector2(9f, 9f);
            iconRt.offsetMax = new Vector2(-9f, -9f);
            var icon = iconGo.AddComponent<Image>();
            if (iconSprite != null)
            {
                icon.sprite = iconSprite;
                icon.color = Color.white;
                icon.preserveAspect = true;
            }
            icon.raycastTarget = false;

            var labelText = MakeLabel(go.transform, "Label", label,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(120f, 0f), TextAnchor.MiddleLeft, size.x > 500f ? 34 : 29,
                new Vector2(size.x - 150f, size.y - 24f));
            labelText.color = danger ? Color.white : MergEraStyle.TextPrimary;
            labelText.fontStyle = FontStyle.Bold;
            MergEraStyle.FitText(labelText, 18);
            return labelText;
        }

        void BuildPrimaryResume(Transform parent)
        {
            var go = new GameObject("ResumeBtn");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 68f);
            rt.sizeDelta = new Vector2(740f, 138f);

            var bg = MergEraStyle.SetRoundedBg(go, MergEraStyle.CornerButton, MergEraStyle.Success);
            MergEraStyle.AddShadow(bg, 0.20f, -5f);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(OnResume);
            MergEraStyle.StyleButton(btn, MergEraStyle.Success);
            go.AddComponent<UIButtonPress>();

            MakeIcon(go.transform, "ResumeIcon", MergEraUIArt.Resume,
                new Vector2(0f, 0.5f), new Vector2(68f, 0f), new Vector2(82f, 82f), new Vector2(0f, 0.5f));

            var label = MakeLabel(go.transform, "Label", MergEraLocale.Get("settings.resume").ToUpperInvariant(),
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(132f, 0f), TextAnchor.MiddleLeft, 48, new Vector2(560f, 92f));
            label.color = Color.white;
            label.fontStyle = FontStyle.Bold;
        }

        string LanguageButtonText()
        {
            string label = MergEraLocale.Get("settings.language");
            string current = MergEraLocale.CurrentLanguage == "fr"
                ? MergEraLocale.Get("settings.language_fr")
                : MergEraLocale.Get("settings.language_en");
            return $"{label}: {current}";
        }

        void OnToggleLanguage()
        {
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            string next = MergEraLocale.CurrentLanguage == "fr" ? "en" : "fr";
            if (profile != null) profile.SetLanguage(next);
            else MergEraLocale.SetLanguage(next);
            if (languageButtonLabel != null) languageButtonLabel.text = LanguageButtonText();
        }

        void OnHowToPlay()
        {
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            if (tutorial == null) tutorial = FindAnyObjectByType<TutorialOverlay>();
            Hide();
            if (tutorial != null) tutorial.Show();
        }

        void OnDailyQuests() => OpenSubPanel(ref dailyQuestPanel);
        void OnAchievements() => OpenSubPanel(ref achievementsPanel);
        void OnBackupProfile() => OpenSubPanel(ref profileBackupPanel);

        void OpenSubPanel<T>(ref T panel) where T : ModalPanel
        {
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            if (panel == null) panel = FindAnyObjectByType<T>();
            Hide();
            if (panel != null) panel.Show();
        }

        /// Local wrapper around MergEraUI.MakeText that defaults the colour to TextPrimary so
        /// the Settings card reads cleanly against the warm BgSurface — most labels here are
        /// dark on light, unlike the modal-on-dim panels that use white text.
        static Text MakeLabel(Transform parent, string name, string content,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, TextAnchor align, int size, Vector2 sizeDelta)
        {
            var t = MergEraUI.MakeText(parent, name, content, anchorMin, anchorMax, pivot, anchoredPos, align, size, sizeDelta);
            t.color = MergEraStyle.TextPrimary;
            return t;
        }

        static Image MakeIcon(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            return MakeIcon(parent, name, sprite, anchor, pos, size, new Vector2(0.5f, 1f));
        }

        static Image MakeIcon(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size, Vector2 pivot)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = sprite != null ? sprite : MergeSprites.Circle;
            img.color = sprite != null ? Color.white : MergEraStyle.TextMuted;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }
    }
}
