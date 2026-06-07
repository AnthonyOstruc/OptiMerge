using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MergEra
{
    /// Reusable two-button yes/no popup. Call Show(...) with labels and callbacks. Sits above
    /// other panels in the sorting order and doesn't touch Time.timeScale — it's typically
    /// opened from another modal that already paused the game.
    public class ConfirmDialog : MonoBehaviour
    {
        Canvas canvas;
        GameObject root;

        Text titleText;
        Text messageText;
        Text confirmLabelText;
        Text cancelLabelText;

        UnityAction onConfirm;
        UnityAction onCancel;

        void Start()
        {
            canvas = MergEraUI.BuildModalCanvas(gameObject, "ConfirmDialogCanvas", 1250);
            root = MergEraUI.BuildFullscreenRoot(canvas);
            BuildLayout();
            Hide();
        }

        public void Show(string title, string message,
            string confirmLabel, string cancelLabel,
            UnityAction onConfirm, UnityAction onCancel = null)
        {
            this.onConfirm = onConfirm;
            this.onCancel = onCancel;
            if (titleText != null) titleText.text = title;
            if (messageText != null) messageText.text = message;
            if (confirmLabelText != null) confirmLabelText.text = confirmLabel;
            if (cancelLabelText != null) cancelLabelText.text = cancelLabel;
            if (root != null) root.SetActive(true);
        }

        public void Hide()
        {
            if (root != null) root.SetActive(false);
        }

        void OnConfirmClicked()
        {
            var cb = onConfirm;
            Hide();
            cb?.Invoke();
        }

        void OnCancelClicked()
        {
            var cb = onCancel;
            Hide();
            cb?.Invoke();
        }

        void BuildLayout()
        {
            MergEraUI.BuildBackdrop(root.transform, new Color(0.30f, 0.16f, 0.08f, 0.52f));

            var card = new GameObject("Card");
            card.transform.SetParent(root.transform, false);
            var cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(820, 600);
            cardRt.anchoredPosition = Vector2.zero;
            var cardBg = MergEraStyle.SetRoundedBg(card, MergEraStyle.CornerCard, MergEraStyle.BgSurface);
            MergEraStyle.AddShadow(cardBg, 0.24f, -8f);
            card.AddComponent<UIPopIn>();

            titleText = MergEraUI.MakeText(card.transform, "Title", MergEraLocale.Get("confirm.default_title"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -60), TextAnchor.UpperCenter, 56, new Vector2(740, 80));
            titleText.color = MergEraStyle.TextPrimary;

            messageText = MergEraUI.MakeText(card.transform, "Message", MergEraLocale.Get("confirm.default_message"),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, 40), TextAnchor.MiddleCenter, 36, new Vector2(740, 120));
            messageText.color = MergEraStyle.TextSecondary;

            var confirmButton = MergEraUI.MakeButton(card.transform, "ConfirmBtn", MergEraLocale.Get("common.confirm"),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 200), new Vector2(680, 130), 44,
                MergEraStyle.Success, OnConfirmClicked);
            confirmLabelText = confirmButton.GetComponentInChildren<Text>();

            var cancelButton = MergEraUI.MakeButton(card.transform, "CancelBtn", MergEraLocale.Get("common.cancel"),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 50), new Vector2(680, 120), 38,
                MergEraStyle.BgElevated, OnCancelClicked);
            cancelLabelText = cancelButton.GetComponentInChildren<Text>();
        }
    }
}
