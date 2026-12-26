using UnityEngine;
using UnityEngine.UIElements;

namespace Sentinal.UIToolkit
{
    /// <summary>
    /// Lightweight per-screen, per-tab, or persistent-chrome presenter that owns a <typeparamref name="TViewModel"/>'s
    /// lifetime and binds it as the <see cref="VisualElement.dataSource"/> of its <see cref="UIToolkitViewHost"/>
    /// (or directly on a sibling <see cref="PanelRenderer"/> when no <see cref="SentinalView"/> is needed) across UXML
    /// live reloads.
    /// </summary>
    public abstract class UIToolkitViewPresenter<TViewModel> : MonoBehaviour
        where TViewModel : class
    {
        private UIToolkitViewHost host;
        private PanelRenderer directPanelRenderer;
        private SentinalView view;
        private TViewModel viewModel;

        protected UIToolkitViewHost Host => host;
        protected PanelRenderer PanelRenderer => host != null ? host.PanelRenderer : directPanelRenderer;
        protected SentinalView View => view;
        public TViewModel ViewModel => viewModel;

        protected abstract TViewModel CreateViewModel();

        protected virtual void OnViewModelCreated(TViewModel model) { }

        protected virtual void OnRootBound(VisualElement root) { }

        protected virtual void OnViewOpened() { }

        protected virtual void OnViewClosed() { }

        protected virtual void Awake()
        {
            TryGetComponent(out host);
            TryGetComponent(out view);
            if (host == null)
                TryGetComponent(out directPanelRenderer);

            if (host == null && directPanelRenderer == null)
            {
                Debug.LogError(
                    $"{name} ({GetType().Name}) expected a {nameof(UIToolkitViewHost)} or {nameof(PanelRenderer)} on the same GameObject.",
                    this
                );
            }

            viewModel = CreateViewModel();
            if (viewModel != null)
                OnViewModelCreated(viewModel);
        }

        protected virtual void OnEnable()
        {
            if (host != null)
            {
                host.RootReloaded += HandleRootReloaded;
                BindRoot(host.RootElement);
            }
            else if (directPanelRenderer != null)
            {
                directPanelRenderer.RegisterUIReloadCallback(HandleDirectPanelReload);
            }

            if (view != null)
            {
                view.Opened += HandleViewOpened;
                view.Closed += HandleViewClosed;
            }
        }

        protected virtual void OnDisable()
        {
            if (host != null)
                host.RootReloaded -= HandleRootReloaded;
            else if (directPanelRenderer != null)
                directPanelRenderer.UnregisterUIReloadCallback(HandleDirectPanelReload);

            if (view != null)
            {
                view.Opened -= HandleViewOpened;
                view.Closed -= HandleViewClosed;
            }
        }

        private void HandleRootReloaded(VisualElement root) => BindRoot(root);

        private void HandleDirectPanelReload(PanelRenderer renderer, VisualElement root, int version) => BindRoot(root);

        private void BindRoot(VisualElement root)
        {
            if (root == null || viewModel == null)
                return;

            root.dataSource = viewModel;
            OnRootBound(root);
        }

        private void HandleViewOpened() => OnViewOpened();

        private void HandleViewClosed() => OnViewClosed();
    }
}
