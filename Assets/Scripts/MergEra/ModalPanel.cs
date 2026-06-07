#if false
using UnityEngine;

namespace MergEra
{
    // Import sentinel: remove after Unity picks this script up.
    /// Base class for modal panels that pause gameplay while open. Derived panels keep their
    /// own dependency wiring and layout, but inherit the canvas/root construction and the
    /// Show/Hide-with-Time.timeScale pattern that every modal would otherwise reimplement.
    ///
    /// Usage from a derived class:
    /// <code>
    /// void Start()
    /// {
    ///     // Resolve dependencies first.
    ///     if (profile == null) profile = PlayerProfile.Instance;
    ///     // Then build the canvas + run BuildLayout() + hide.
    ///     InitializeModal("MyPanelCanvas", 1290);
    ///     // Subscribe to events last.
    ///     if (profile != null) profile.OnSomething += HandleSomething;
    /// }
    /// </code>
    public abstract class ModalPanel : MonoBehaviour
    {
        protected Canvas canvas;
        protected GameObject root;
        protected bool isOpen;
        protected float resumeTimeScale = 1f;

        /// Override to false for panels that should leave the gameplay clock running
        /// (e.g. the HUD or a non-pausing overlay).
        protected virtual bool PausesGame => true;

        /// Builds the canvas + fullscreen root, then runs the derived BuildLayout() and hides
        /// the panel. Call this from the derived Start() after resolving dependencies.
        protected void InitializeModal(string canvasName, int sortingOrder)
        {
            canvas = MergEraUI.BuildModalCanvas(gameObject, canvasName, sortingOrder);
            root = MergEraUI.BuildFullscreenRoot(canvas);
            BuildLayout();
            Hide();
        }

        /// Construct the panel's content under `root`. Called once from InitializeModal.
        protected abstract void BuildLayout();

        /// Override to refresh dynamic content right before the panel is shown.
        protected virtual void OnShow() {}

        /// Override for cleanup that should run when the panel is hidden.
        protected virtual void OnHide() {}

        public virtual void Show()
        {
            if (!isOpen)
            {
                if (PausesGame)
                {
                    resumeTimeScale = Time.timeScale == 0f ? 1f : Time.timeScale;
                    Time.timeScale = 0f;
                }
                isOpen = true;
            }
            if (root != null) root.SetActive(true);
            OnShow();
        }

        public virtual void Hide()
        {
            if (isOpen)
            {
                if (PausesGame) Time.timeScale = resumeTimeScale;
                isOpen = false;
            }
            if (root != null) root.SetActive(false);
            OnHide();
        }

        public void Toggle()
        {
            if (isOpen) Hide();
            else Show();
        }
    }
}
#endif
