using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sentinal.UIToolkit
{
    /// <summary>How <see cref="UIToolkitSentinalView"/> hides and reveals its visual tree.</summary>
    public enum UIToolkitVisibilityMode
    {
        [Tooltip(
            "Toggles display:none / flex and pickingMode on the root element so bindings and scroll state survive open/close without reloading the visual tree."
        )]
        DisplayStyle,

        [Tooltip("Toggles PanelRenderer.enabled (top-level views only).")]
        RendererEnable,
    }

    /// <summary>
    /// Unity 6.7+ UI Toolkit <see cref="SentinalView"/> subclass built on <see cref="PanelRenderer"/> and
    /// <see cref="PanelRenderer.VersionedUIReloadCallback"/>. Owns panel/container binding, visibility, and sorting
    /// order; delegates focus management to <see cref="UIToolkitFocusScope"/> and modal edit checks to
    /// <see cref="IEditModeElement"/> controls — all in one component.
    /// </summary>
    [AddComponentMenu("Sentinal/UI Toolkit/UI Toolkit Sentinal View")]
    [NoAutoStaticsCleanup]
    public sealed class UIToolkitSentinalView : SentinalView
    {
        private static readonly HashSet<UIToolkitSentinalView> ActiveViews = new();

        [Header("UI Toolkit Panel")]
        [SerializeField]
        [Tooltip("PanelRenderer hosting this view. Resolves on this GameObject when omitted.")]
        private PanelRenderer panelRenderer;

        [SerializeField]
        [Tooltip("Optional Unity 6.7 VisualElementReference for a sub-view sharing a PanelRenderer.")]
        private VisualElementReference containerElement = new();

        [SerializeField]
        [Tooltip("Optional UXML element name used when Container Element is not assigned (for dynamic UI/tests).")]
        private string containerElementName = "";

        [SerializeField]
        [Tooltip("DisplayStyle preserves live bindings and scroll state; RendererEnable toggles PanelRenderer.enabled.")]
        private UIToolkitVisibilityMode visibilityMode = UIToolkitVisibilityMode.DisplayStyle;

        [Header("UI Toolkit Focus")]
        [SerializeField]
        [Tooltip("Optional Unity 6.7 VisualElementReference focused when this view gains focus.")]
        private VisualElementReference firstSelectedElement = new();

        [SerializeField]
        [Tooltip("Optional UXML name focused when First Selected Element is not assigned (for dynamic UI/tests).")]
        private string firstSelectedElementName = "";

        [SerializeField]
        [Tooltip("Automatically focus the first focusable descendant when no initial element is configured.")]
        private bool autoSelectFirstFocusable;

        [SerializeField]
        [Tooltip("Keep keyboard/gamepad focus inside this view while it is the active focused view.")]
        private bool trapFocus = true;

        [Header("Panel Sorting")]
        [SerializeField]
        [Tooltip("Sync PanelRenderer.sortingOrder from Sentinal's layer stacking order (top-level views only).")]
        private bool syncSortingOrderWithLayer;

        [SerializeField]
        private int baseSortingOrder;

        [SerializeField]
        private int sortingOrderStep = 10;

        /// <summary>Raised whenever the underlying <see cref="PanelRenderer"/> loads or reloads its visual tree.</summary>
        public event Action<VisualElement> RootReloaded;

        private readonly UIToolkitFocusScope focusScope = new();
        private readonly VisualElementReferenceTracker containerRefTracker = new();
        private readonly VisualElementReferenceTracker firstSelectedRefTracker = new();

        private PanelRenderer subscribedRenderer;
        private VisualElement panelRoot;
        private VisualElement boundRoot;
        private int lastReloadVersion = -1;
        private bool visibleState;
        private bool initialSyncDone;

        public PanelRenderer PanelRenderer => ResolvePanelRenderer(logIfMissing: false);

        public VisualElement RootElement => ResolveRootElement();

        public VisualElement LastFocusedElement => focusScope.LastFocusedElement;

        public bool AutoSelectFirstFocusable
        {
            get => autoSelectFirstFocusable;
            set => autoSelectFirstFocusable = value;
        }

        public bool TrapFocus
        {
            get => trapFocus;
            set => trapFocus = value;
        }

        public UIToolkitVisibilityMode VisibilityMode
        {
            get => visibilityMode;
            set => visibilityMode = value;
        }

        public bool SyncSortingOrderWithLayer
        {
            get => syncSortingOrderWithLayer;
            set => syncSortingOrderWithLayer = value;
        }

        protected override bool UsesGameObjectActivation => false;

        public override bool IsActive
        {
            get
            {
                if (!gameObject.activeInHierarchy || !visibleState)
                    return false;

                PanelRenderer renderer = ResolvePanelRenderer(logIfMissing: false);
                if (renderer == null || !renderer.enabled)
                    return false;

                if (panelRoot == null)
                    return true;

                VisualElement root = ResolveRootElement();
                return root != null && root.style.display != DisplayStyle.None;
            }
        }

        public override bool HasFocusedElement => focusScope.HasFocusedElement();

        public override bool IsEditingText
        {
            get
            {
                VisualElement focused = GetFocusedElementInScope();
                if (focused == null)
                    return false;

                IEditModeElement editElement = FindEditModeAncestor(focused);
                if (editElement is TextField)
                    return editElement.IsEditing;

                return IsEditableTextTarget(focused);
            }
        }

        public override bool HasActiveEdit => FindActiveEditElement() != null || IsEditingText;

        /// <summary>Configures this view from code or tests before opening.</summary>
        public void Configure(
            PanelRenderer renderer,
            string containerName = "",
            UIToolkitVisibilityMode mode = UIToolkitVisibilityMode.DisplayStyle,
            string firstSelectedName = ""
        )
        {
            UnregisterReloadCallback();
            panelRenderer = renderer;
            containerElementName = containerName ?? string.Empty;
            visibilityMode = mode;
            firstSelectedElementName = firstSelectedName ?? string.Empty;
            focusScope.ClearMemory();
            lastReloadVersion = -1;
            if (isActiveAndEnabled)
                RegisterReloadCallback();
        }

        public override bool TryCancelEditing()
        {
            IEditModeElement editElement = FindActiveEditElement();
            if (editElement == null)
                return false;

            editElement.CancelEdit();
            return true;
        }

        protected override void ApplyVisible(bool visible)
        {
            visibleState = visible;
            initialSyncDone = true;

            PanelRenderer renderer = ResolvePanelRenderer(logIfMissing: true);
            if (renderer == null)
                return;

            if (visibilityMode == UIToolkitVisibilityMode.RendererEnable && !HasContainerTarget())
            {
                renderer.enabled = visible;
                if (visible)
                    RegisterReloadCallback();
                SyncSharedPanelFocusIsolation();
                return;
            }

            if (visible && !renderer.enabled)
                renderer.enabled = true;

            VisualElement root = ResolveRootElement();
            if (root != null)
            {
                if (!ReferenceEquals(root, boundRoot))
                    BindRoot(root);

                ApplyDisplayStyle(root, visible);
            }

            SyncSharedPanelFocusIsolation();
        }

        protected override void ApplyFocus(bool rememberLast, bool selectNothing)
        {
            SyncSharedPanelFocusIsolation();

            VisualElement root = ResolveRootElement();
            if (root == null)
                return;

            if (!ReferenceEquals(root, boundRoot))
                BindRoot(root);

            focusScope.ApplyFocus(ResolveFirstSelected(root), autoSelectFirstFocusable, rememberLast, selectNothing);
        }

        protected override void SaveFocus() => focusScope.SaveFocus();

        protected override void OnApplySortOrder(int layerOrder)
        {
            if (!syncSortingOrderWithLayer || HasContainerTarget())
                return;

            PanelRenderer renderer = ResolvePanelRenderer(logIfMissing: false);
            if (renderer != null)
                renderer.sortingOrder = baseSortingOrder + layerOrder * sortingOrderStep;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => ActiveViews.Clear();

        protected override void Awake()
        {
            focusScope.Configure(
                scopeRootResolver: ResolveFocusScopeRoot,
                activeViewFocusedCheck: () => SentinalViewRouter.IsFocusWithin(this),
                trapEnabledCheck: () => trapFocus,
                viewVisibleCheck: () => visibleState,
                recoverFocusAction: () =>
                {
                    if (!SelectNothing)
                        ApplyFocus(RememberLastSelected, selectNothing: false);
                }
            );
            base.Awake();
        }

        protected override void OnEnable()
        {
            ActiveViews.Add(this);
            containerRefTracker.Bind(containerElement, _ => RebindCurrentRoot());
            firstSelectedRefTracker.Bind(firstSelectedElement);
            SentinalViewRouter.OnSwitch += HandleViewSwitch;
            RegisterReloadCallback();

            // Hide initial authored tree directly (without base activation guard) before base.OnEnable().
            if (!initialSyncDone && State == ViewState.Closed)
                ApplyVisible(false);

            base.OnEnable();
        }

        protected override void OnDisable()
        {
            ActiveViews.Remove(this);
            SentinalViewRouter.OnSwitch -= HandleViewSwitch;
            containerRefTracker.Unbind();
            firstSelectedRefTracker.Unbind();
            UnregisterReloadCallback();
            focusScope.Detach();
            boundRoot = null;
            panelRoot = null;
            lastReloadVersion = -1;
            base.OnDisable();
        }

        private void HandleViewSwitch(SentinalView previous, SentinalView current) => SyncSharedPanelFocusIsolation();

        private void OnUIReload(PanelRenderer renderer, VisualElement root, int version)
        {
            panelRoot = root;
            if (lastReloadVersion == version && ReferenceEquals(boundRoot, ResolveRootElement()))
                return;

            lastReloadVersion = version;
            RebindCurrentRoot();
        }

        private void RebindCurrentRoot()
        {
            VisualElement root = ResolveRootElement();
            BindRoot(root);
            if (root == null)
                return;

            if (visibilityMode == UIToolkitVisibilityMode.DisplayStyle || HasContainerTarget())
                ApplyDisplayStyle(root, visibleState);

            RootReloaded?.Invoke(root);
            SyncSharedPanelFocusIsolation();

            if (visibleState && IsCurrent())
                ApplyFocus(RememberLastSelected, SelectNothing);
        }

        private void BindRoot(VisualElement root)
        {
            boundRoot = root;
            focusScope.Attach(root, panelRoot);
        }

        private void SyncSharedPanelFocusIsolation()
        {
            bool sharesPanelWithFocused = false;
            IPanel myPanel = panelRoot?.panel;

            if (visibleState && myPanel != null && !SentinalViewRouter.IsFocusWithin(this))
            {
                foreach (UIToolkitSentinalView other in ActiveViews)
                {
                    if (
                        other != this
                        && other.visibleState
                        && other.panelRoot?.panel == myPanel
                        && SentinalViewRouter.IsFocusWithin(other)
                    )
                    {
                        sharesPanelWithFocused = true;
                        break;
                    }
                }
            }

            focusScope.SyncSharedPanelSuppression(sharesPanelWithFocused);
        }

        private void RegisterReloadCallback()
        {
            PanelRenderer renderer = ResolvePanelRenderer(logIfMissing: false);
            if (ReferenceEquals(subscribedRenderer, renderer))
                return;

            UnregisterReloadCallback();
            subscribedRenderer = renderer;
            if (subscribedRenderer != null)
                subscribedRenderer.RegisterUIReloadCallback(OnUIReload);
        }

        private void UnregisterReloadCallback()
        {
            if (subscribedRenderer == null)
                return;

            subscribedRenderer.UnregisterUIReloadCallback(OnUIReload);
            subscribedRenderer = null;
        }

        private bool HasContainerTarget() =>
            VisualElementReferenceTracker.IsAssigned(containerElement) || !string.IsNullOrEmpty(containerElementName);

        private PanelRenderer ResolvePanelRenderer(bool logIfMissing)
        {
            if (panelRenderer != null)
                return panelRenderer;

            if (VisualElementReferenceTracker.IsAssigned(containerElement))
                return containerElement.panelRenderer;

            if (TryGetComponent(out PanelRenderer sibling))
            {
                panelRenderer = sibling;
                return panelRenderer;
            }

            if (logIfMissing)
            {
                Debug.LogError(
                    $"[Sentinal] {name} ({nameof(UIToolkitSentinalView)}) expected a {nameof(PanelRenderer)} assigned or on the same GameObject; actual: none.",
                    this
                );
            }

            return null;
        }

        private VisualElement ResolveRootElement()
        {
            if (VisualElementReferenceTracker.IsAssigned(containerElement))
                return containerRefTracker.Resolved;

            if (panelRoot == null)
                return null;

            return string.IsNullOrEmpty(containerElementName)
                ? panelRoot
                : panelRoot.Q<VisualElement>(containerElementName);
        }

        private VisualElement ResolveFocusScopeRoot()
        {
            if (IsTab && Parent is UIToolkitSentinalView parentView)
            {
                VisualElement parentRoot = parentView.ResolveRootElement();
                if (parentRoot != null)
                    return parentRoot;
            }

            return ResolveRootElement();
        }

        private VisualElement ResolveFirstSelected(VisualElement root)
        {
            if (VisualElementReferenceTracker.IsAssigned(firstSelectedElement))
                return firstSelectedRefTracker.Resolved;

            return string.IsNullOrEmpty(firstSelectedElementName)
                ? null
                : root.Q<VisualElement>(firstSelectedElementName);
        }

        private VisualElement GetFocusedElementInScope()
        {
            VisualElement scope = ResolveFocusScopeRoot();
            if (scope == null || scope.panel == null)
                return null;

            return scope.panel.focusController?.focusedElement is VisualElement focused
                && UIToolkitFocusScope.IsDescendantOrSelf(scope, focused)
                ? focused
                : null;
        }

        private IEditModeElement FindActiveEditElement()
        {
            IEditModeElement edit = FindEditModeAncestor(GetFocusedElementInScope());
            return edit != null && edit.IsEditing ? edit : null;
        }

        private static IEditModeElement FindEditModeAncestor(VisualElement element)
        {
            VisualElement current = element;
            while (current != null)
            {
                if (current is IEditModeElement editElement)
                    return editElement;
                current = current.hierarchy.parent;
            }

            return null;
        }

        private static bool IsEditableTextTarget(VisualElement element)
        {
            if (element == null)
                return false;

            if (element is ITextEdition edition)
                return !edition.isReadOnly;

            int count = element.hierarchy.childCount;
            for (int i = 0; i < count; i++)
            {
                if (IsEditableTextTarget(element.hierarchy[i]))
                    return true;
            }

            return false;
        }

        private static void ApplyDisplayStyle(VisualElement root, bool visible)
        {
            root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            root.pickingMode = visible ? PickingMode.Position : PickingMode.Ignore;
            root.SetEnabled(visible);
        }
    }
}
