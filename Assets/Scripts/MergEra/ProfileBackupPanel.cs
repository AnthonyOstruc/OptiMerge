using UnityEngine;
using UnityEngine.UI;

namespace MergEra
{
    /// Backup / restore the player's profile JSON via the system clipboard. Critical for
    /// shipping — players who reinstall the app shouldn't lose progress, and testers can
    /// jump between devices without copying save files manually.
    public class ProfileBackupPanel : ModalPanel
    {
        public PlayerProfile profile;
        public ConfirmDialog confirmDialog;

        Text feedbackText;
        Text previewText;

        void Start()
        {
            if (profile == null) profile = PlayerProfile.Instance != null ? PlayerProfile.Instance : FindAnyObjectByType<PlayerProfile>();
            if (confirmDialog == null) confirmDialog = FindAnyObjectByType<ConfirmDialog>();
            InitializeModal("ProfileBackupCanvas", 1290);
        }

        protected override void OnShow()
        {
            RefreshPreview();
            SetFeedback("", MergEraStyle.TextSecondary);
        }

        void RefreshPreview()
        {
            if (previewText == null || profile == null) return;
            string json = profile.ExportToJson();
            // The full JSON is too long to show comfortably; show a truncated preview so the
            // player can see "yes, something was generated."
            previewText.text = json.Length > 280 ? json.Substring(0, 280) + "…" : json;
        }

        void SetFeedback(string message, Color color)
        {
            if (feedbackText == null) return;
            feedbackText.text = message;
            feedbackText.color = color;
        }

        void OnCopyClicked()
        {
            if (profile == null) return;
            string json = profile.ExportToJson();
            GUIUtility.systemCopyBuffer = json;
            SetFeedback(MergEraLocale.Get("backup.copy_success"), MergEraStyle.SuccessDark);
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayCoin();
        }

        void OnRestoreClicked()
        {
            string clip = GUIUtility.systemCopyBuffer;
            if (string.IsNullOrWhiteSpace(clip))
            {
                SetFeedback(MergEraLocale.Get("backup.clipboard_empty"), MergEraStyle.Danger);
                return;
            }
            if (confirmDialog == null)
            {
                ApplyRestore(clip);
                return;
            }
            // Restore overwrites everything, so guard it with a confirm dialog.
            confirmDialog.Show(
                title: MergEraLocale.Get("backup.confirm_title"),
                message: MergEraLocale.Get("backup.confirm_body"),
                confirmLabel: MergEraLocale.Get("backup.confirm_yes"),
                cancelLabel: MergEraLocale.Get("common.cancel"),
                onConfirm: () => ApplyRestore(clip));
        }

        void ApplyRestore(string json)
        {
            if (profile == null) return;
            bool ok = profile.TryImportFromJson(json);
            if (ok)
            {
                SetFeedback(MergEraLocale.Get("backup.restore_success"), MergEraStyle.SuccessDark);
                RefreshPreview();
                if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayLevelUp();
            }
            else
            {
                SetFeedback(MergEraLocale.Get("backup.invalid"), MergEraStyle.Danger);
            }
        }

        void OnCloseClicked()
        {
            if (MergEraAudio.Instance != null) MergEraAudio.Instance.PlayClick();
            Hide();
        }

        protected override void BuildLayout()
        {
            MergEraUI.BuildBackdrop(root.transform, new Color(0f, 0f, 0f, 0.78f), OnCloseClicked);

            var card = new GameObject("Card");
            card.transform.SetParent(root.transform, false);
            var cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(920, 1280);
            cardRt.anchoredPosition = Vector2.zero;
            MergEraStyle.SetRoundedBg(card, MergEraStyle.CornerCard, MergEraStyle.BgSurface);
            card.AddComponent<UIPopIn>();

            MergEraUI.MakeCloseButton(card.transform, OnCloseClicked);

            var title = MergEraUI.MakeText(card.transform, "Title", MergEraLocale.Get("backup.title"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -70), TextAnchor.UpperCenter, 56, new Vector2(800, 80));
            title.color = MergEraStyle.TextPrimary;
            title.fontStyle = FontStyle.Bold;

            var help = MergEraUI.MakeText(card.transform, "Help",
                MergEraLocale.Get("backup.help"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -160), TextAnchor.UpperCenter, 24, new Vector2(800, 120));
            help.color = MergEraStyle.TextSecondary;
            help.horizontalOverflow = HorizontalWrapMode.Wrap;

            BuildPreviewBlock(card.transform);

            MergEraUI.MakeButton(card.transform, "CopyBtn", MergEraLocale.Get("backup.copy"),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 430), new Vector2(720, 130), 40,
                MergEraStyle.Primary, OnCopyClicked);

            MergEraUI.MakeButton(card.transform, "RestoreBtn", MergEraLocale.Get("backup.restore"),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 280), new Vector2(720, 130), 40,
                MergEraStyle.Warning, OnRestoreClicked);

            feedbackText = MergEraUI.MakeText(card.transform, "Feedback", "",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 160), TextAnchor.UpperCenter, 26, new Vector2(800, 60));
            feedbackText.color = MergEraStyle.TextSecondary;
            feedbackText.fontStyle = FontStyle.Bold;

            MergEraUI.MakeButton(card.transform, "DoneBtn", MergEraLocale.Get("backup.done"),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 50), new Vector2(720, 110), 36,
                MergEraStyle.Success, OnCloseClicked);
        }

        void BuildPreviewBlock(Transform parent)
        {
            var previewBg = new GameObject("PreviewBg");
            previewBg.transform.SetParent(parent, false);
            var pbRt = previewBg.AddComponent<RectTransform>();
            pbRt.anchorMin = new Vector2(0.5f, 1f);
            pbRt.anchorMax = new Vector2(0.5f, 1f);
            pbRt.pivot = new Vector2(0.5f, 1f);
            pbRt.anchoredPosition = new Vector2(0, -310);
            pbRt.sizeDelta = new Vector2(820, 420);
            var pbImg = MergEraStyle.SetRoundedBg(previewBg, MergEraStyle.CornerButton, MergEraStyle.BgPlayfield.With(0.7f));
            pbImg.raycastTarget = false;

            previewText = MergEraUI.MakeText(previewBg.transform, "Preview", "",
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, TextAnchor.UpperLeft, 18, Vector2.zero);
            previewText.color = MergEraStyle.TextMuted;
            previewText.horizontalOverflow = HorizontalWrapMode.Wrap;
            previewText.verticalOverflow = VerticalWrapMode.Truncate;
            var pvRt = previewText.rectTransform;
            pvRt.anchorMin = Vector2.zero;
            pvRt.anchorMax = Vector2.one;
            pvRt.offsetMin = new Vector2(24, 24);
            pvRt.offsetMax = new Vector2(-24, -24);
        }
    }
}
