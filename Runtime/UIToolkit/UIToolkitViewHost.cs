using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UIElements;

namespace Sentinal.UIToolkit
{
    /// <summary>How <see cref="UIToolkitViewHost"/> hides and reveals its visual tree.</summary>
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
    /// Unity 6.7+ UI Toolkit presentation host for a <see cref="SentinalView"/> built on <see cref="PanelRenderer"/>
    /// and <see cref="PanelRenderer.VersionedUIReloadCallback"/>. Supports Screen Space and World Space panels,
    /// nested sub-views sharing one <see cref="PanelRenderer"/> via <see cref="containerElementName"/>,
    /// <see cref="FocusController"/> focus save/restore, modal focus trapping, layer sorting order sync, and text-field
    /// editing detection.
    /// </summary>
    [AddComponentMenu("Sentinal/UI Toolkit/UI Toolkit View Host")]
    [RequireComponent(typeof(SentinalView))]
    [DisallowMultipleComponent]
    public sealed class UIToolkitViewHost : MonoBehaviour, ISentinalViewPresentation
    {
        public const string TextFieldEditingClassName = "sentinal-textfield--editing";

        [Header("Panel")]
        [SerializeField]
        [Tooltip(
            "PanelRenderer hosting this view. When omitted, resolves on this object or nearest parent PanelRenderer."
        )]
        private PanelRenderer panelRenderer;

        [SerializeField]
        [Tooltip(
            "Optional Unity 6.7 VisualElementReference for a sub-view/popup sharing one PanelRenderer. Takes precedence over Container Element Name."
        )]
        private VisualElementReference containerElement = new();

        [SerializeField]
        [Tooltip(
            "Optional named VisualElement inside the PanelRenderer for sub-views/popups sharing one panel. Leave empty to target the panel root."
        )]
        private string containerElementName = "";

        [SerializeField]
        [Tooltip(
            "DisplayStyle preserves live Unity.Properties DataBindings and scroll state; RendererEnable toggles PanelRenderer.enabled."
        )]
        private UIToolkitVisibilityMode visibilityMode = UIToolkitVisibilityMode.DisplayStyle;

        [Header("Focus")]
        [SerializeField]
        [Tooltip(
            "Optional Unity 6.7 VisualElementReference focused when this view gains focus. Takes precedence over First Selected Element Name."
        )]
        private VisualElementReference firstSelectedElement = new();

        [SerializeField]
        [Tooltip("Name of the VisualElement focused when this view gains focus (UXML name attribute).")]
        private string firstSelectedElementName = "";

        [SerializeField]
        [Tooltip("When First Selected Element Name is empty, automatically focus the first focusable descendant.")]
        private bool autoSelectFirstFocusable;

        [SerializeField]
        [Tooltip(
            "Prevent keyboard/gamepad focus from escaping outside this view while it is the current focused view."
        )]
        private bool trapFocus = true;

        [SerializeField]
        [Tooltip(
            "Require pressing Submit (or clicking with a mouse) to enter text editing on TextFields so directional navigation moves freely past them. Back/Cancel exits edit mode without closing the view."
        )]
        private bool requireSubmitToEditTextFields = true;

        [Header("Sorting")]
        [SerializeField]
        [Tooltip(
            "Sync PanelRenderer.sortingOrder from Sentinal's layer stacking order (top-level PanelRenderer views only)."
        )]
        private bool syncSortingOrderWithLayer;

        [SerializeField]
        [Tooltip("Base sortingOrder applied when Sync Sorting Order With Layer is enabled.")]
        private int baseSortingOrder;

        [SerializeField]
        [Tooltip("Sorting order increment per Sentinal layer step.")]
        private int sortingOrderStep = 10;

        /// <summary>Raised whenever the underlying <see cref="PanelRenderer"/> loads or reloads its visual tree.</summary>
        public event Action<VisualElement> RootReloaded;

        private SentinalView view;
        private PanelRenderer subscribedRenderer;
        private PanelEventHandler cachedEventHandler;
        private VisualElement panelRoot;
        private VisualElement trackedPanelRoot;
        private VisualElement trackedRoot;
        private VisualElement lastFocusedElement;
        private readonly List<VisualElement> suppressedFocusables = new();
        private readonly HashSet<TextField> managedTextFields = new();
        private readonly VisualElementReferenceTracker containerRefTracker = new();
        private readonly VisualElementReferenceTracker firstSelectedRefTracker = new();
        private TextField editingTextField;
        private string editingTextFieldOriginalValue;
        private int lastEndEditFrame = -1;
        private int lastCancelEditFrame = -1;
        private bool focusSuppressed;
        private int lastReloadVersion = -1;
        private bool visibleState;
        private bool initialSyncDone;
        private int focusGeneration;

        public PanelRenderer PanelRenderer => ResolvePanelRenderer();

        public string ContainerElementName
        {
            get => containerElementName;
            set
            {
                string next = value ?? string.Empty;
                if (containerElementName == next)
                    return;

                DetachRootCallbacks();
                containerElementName = next;
                lastFocusedElement = null;
                BindRootCallbacks(ResolveRootElement());
            }
        }

        public string FirstSelectedElementName
        {
            get => firstSelectedElementName;
            set
            {
                firstSelectedElementName = value ?? string.Empty;
                if (view != null && view.IsCurrent() && (!view.RememberLastSelected || lastFocusedElement == null))
                    ApplyFocus(view.RememberLastSelected, view.SelectNothing);
            }
        }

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

        public bool RequireSubmitToEditTextFields
        {
            get => requireSubmitToEditTextFields;
            set
            {
                if (requireSubmitToEditTextFields == value)
                    return;

                requireSubmitToEditTextFields = value;
                if (trackedRoot != null)
                {
                    if (requireSubmitToEditTextFields)
                        GateManagedTextFields(trackedRoot);
                    else
                        ReleaseManagedTextFields();
                }
            }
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

        public VisualElement LastFocusedElement => lastFocusedElement;

        /// <summary>The resolved VisualElement controlled by this host, or null if the PanelRenderer has not loaded yet.</summary>
        public VisualElement RootElement => ResolveRootElement();

        public bool IsPresentationActive
        {
            get
            {
                if (!gameObject.activeInHierarchy || !visibleState)
                    return false;

                PanelRenderer renderer = ResolvePanelRenderer();
                if (renderer == null || !renderer.enabled)
                    return false;

                if (panelRoot == null)
                    return true;

                VisualElement root = ResolveRootElement();
                return root != null && root.style.display != DisplayStyle.None;
            }
        }

        public bool HasFocusedElement
        {
            get
            {
                if (!visibleState)
                    return false;

                VisualElement scope = ResolveFocusScopeRoot();
                if (scope == null || scope.panel == null)
                    return false;

                FocusController focusController = scope.panel.focusController;
                if (focusController?.focusedElement is not VisualElement focused || !IsDescendantOrSelf(scope, focused))
                    return false;

                EventSystem eventSystem = EventSystem.current;
                if (eventSystem == null)
                    return true;

                PanelEventHandler handler = ResolvePanelEventHandler(scope.panel);
                return handler != null && eventSystem.currentSelectedGameObject == handler.gameObject;
            }
        }

        /// <summary>Configures this host from code or tests before opening its view.</summary>
        public void Configure(
            PanelRenderer renderer,
            string containerName = "",
            UIToolkitVisibilityMode mode = UIToolkitVisibilityMode.DisplayStyle,
            string firstSelectedName = ""
        )
        {
            UnregisterReloadCallback();
            DetachRootCallbacks();
            panelRenderer = renderer;
            containerElementName = containerName ?? string.Empty;
            visibilityMode = mode;
            firstSelectedElementName = firstSelectedName ?? string.Empty;
            panelRoot = null;
            lastReloadVersion = -1;
            lastFocusedElement = null;
            initialSyncDone = false;

            if (isActiveAndEnabled)
                RegisterReloadCallback();

            SyncInitialVisibility();
        }

        public void SetVisible(bool visible)
        {
            visibleState = visible;
            initialSyncDone = true;
            focusGeneration++;

            PanelRenderer renderer = ResolvePanelRenderer();
            if (renderer == null)
                return;

            EnsureReloadCallbackRegistered(renderer);

            bool useRendererEnable = visibilityMode == UIToolkitVisibilityMode.RendererEnable && !HasContainerTarget();
            if (useRendererEnable)
            {
                if (renderer.enabled != visible)
                    renderer.enabled = visible;

                if (!visible)
                {
                    DetachRootCallbacks();
                    lastFocusedElement = null;
                }
                else
                {
                    VisualElement currentRoot = ResolveRootElement();
                    if (currentRoot != null)
                        BindRootCallbacks(currentRoot);
                }

                return;
            }

            if (visible && !renderer.enabled)
                renderer.enabled = true;

            VisualElement root = ResolveRootElement();
            if (root == null)
                return;

            BindRootCallbacks(root);
            ApplyDisplayStyle(root, visible);
            if (visible && requireSubmitToEditTextFields)
                CollectEditableTextFields(root);
            SyncFocusInteractivity();
        }

        public void ApplyFocus(bool rememberLast, bool selectNothing)
        {
            SyncFocusInteractivity();
            VisualElement root = ResolveRootElement();
            if (root == null)
                return;

            int generation = ++focusGeneration;
            if (!TryApplyFocusImmediate(root, rememberLast, selectNothing))
                ScheduleFocusRetry(root, generation, rememberLast, selectNothing, remainingAttempts: 8);
        }

        private void ScheduleFocusRetry(
            VisualElement root,
            int generation,
            bool rememberLast,
            bool selectNothing,
            int remainingAttempts
        )
        {
            if (remainingAttempts <= 0)
                return;

            root.schedule.Execute(() =>
            {
                if (this == null || generation != focusGeneration || !visibleState)
                    return;

                VisualElement currentRoot = ResolveRootElement();
                if (currentRoot == null)
                    return;

                if (!TryApplyFocusImmediate(currentRoot, rememberLast, selectNothing))
                    ScheduleFocusRetry(currentRoot, generation, rememberLast, selectNothing, remainingAttempts - 1);
            });
        }

        public void SaveFocus()
        {
            VisualElement root = ResolveRootElement();
            if (root == null || root.panel == null)
                return;

            FocusController focusController = root.panel.focusController;
            if (focusController == null)
                return;

            if (focusController.focusedElement is VisualElement focused && IsDescendantOrSelf(root, focused))
                lastFocusedElement = focused;
        }

        public bool IsEditingText()
        {
            if (requireSubmitToEditTextFields && editingTextField != null)
                return true;

            VisualElement root = ResolveRootElement();
            if (root == null || root.panel == null)
                return false;

            FocusController focusController = root.panel.focusController;
            if (focusController == null)
                return false;

            Focusable focused = focusController.focusedElement;
            if (focused == null)
                return false;

            if (focused is VisualElement element && !IsDescendantOrSelf(root, element))
                return false;

            return IsEditableTextFocusable(focused);
        }

        public bool HasActiveEdit
        {
            get
            {
                if (editingTextField != null || IsEditingText())
                    return true;

                if (Time.frameCount - lastCancelEditFrame <= 1)
                    return true;

                VisualElement scope = ResolveFocusScopeRoot();
                return scope?.panel?.focusController?.focusedElement is SpinnerElement sp && sp.IsEditing;
            }
        }

        public bool TryCancelEditing()
        {
            if (editingTextField != null)
            {
                EndTextFieldEdit(keepFocus: true, revert: true);
                lastCancelEditFrame = -1;
                return true;
            }

            VisualElement scope = ResolveFocusScopeRoot();
            if (scope?.panel?.focusController?.focusedElement is SpinnerElement sp && sp.IsEditing)
            {
                sp.SetEditing(false);
                lastCancelEditFrame = -1;
                return true;
            }

            // NavigationCancelEvent on the UI Toolkit panel may have exited edit mode on this frame or the previous
            // frame before ViewDismissalInputHandler's next-frame HandleBack ran; consume that Back press cleanly.
            if (lastCancelEditFrame >= 0 && Time.frameCount - lastCancelEditFrame <= 1)
            {
                lastCancelEditFrame = -1;
                return true;
            }

            return false;
        }

        public void SetSortOrder(int layerOrder)
        {
            if (!syncSortingOrderWithLayer || HasContainerTarget())
                return;

            PanelRenderer renderer = ResolvePanelRenderer();
            if (renderer != null)
                renderer.sortingOrder = baseSortingOrder + layerOrder * sortingOrderStep;
        }

        private void OnUIReload(PanelRenderer renderer, VisualElement root, int version)
        {
            panelRoot = root;
            BindPanelRootCallbacks(panelRoot);
            bool versionChanged = lastReloadVersion != version;
            VisualElement resolved = ResolveRootElement();

            if (!versionChanged && ReferenceEquals(trackedRoot, resolved))
            {
                if (resolved != null && ShouldControlDisplayStyle())
                    ApplyDisplayStyle(resolved, visibleState);
                SyncFocusInteractivity();
                return;
            }

            RestoreSuppressedFocusables();
            lastReloadVersion = version;
            if (versionChanged)
                lastFocusedElement = null;

            BindRootCallbacks(resolved);

            if (resolved != null && ShouldControlDisplayStyle())
                ApplyDisplayStyle(resolved, visibleState);

            if (resolved != null && visibleState && requireSubmitToEditTextFields)
                CollectEditableTextFields(resolved);

            SyncFocusInteractivity();

            if (visibleState && view != null && view.IsCurrent())
                ApplyFocus(view.RememberLastSelected, view.SelectNothing);

            RootReloaded?.Invoke(resolved);
        }

        private bool ShouldControlDisplayStyle() =>
            visibilityMode == UIToolkitVisibilityMode.DisplayStyle || HasContainerTarget();

        private bool HasContainerTarget() =>
            VisualElementReferenceTracker.IsAssigned(containerElement) || !string.IsNullOrEmpty(containerElementName);

        private bool TryApplyFocusImmediate(VisualElement root, bool rememberLast, bool selectNothing)
        {
            if (root.panel == null || root.resolvedStyle.display == DisplayStyle.None)
                return false;

            FocusController focusController = root.panel.focusController;
            if (focusController == null)
                return false;

            if (selectNothing)
            {
                if (focusController.focusedElement is VisualElement current && IsDescendantOrSelf(root, current))
                    current.Blur();
                return true;
            }

            VisualElement target = ResolveFocusTarget(root, rememberLast);
            if (target == null)
                return EnsureEventSystemSelected(root.panel);

            bool eventSystemReady = EnsureEventSystemSelected(root.panel);

            if (focusController.focusedElement != target)
                target.Focus();

            return focusController.focusedElement == target && eventSystemReady;
        }

        private bool EnsureEventSystemSelected(IPanel panel)
        {
            if (panel == null)
                return false;

            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
                return true;

            PanelEventHandler handler = ResolvePanelEventHandler(panel);
            if (handler == null)
                return false;

            if (eventSystem.currentSelectedGameObject == handler.gameObject)
                return true;

            if (eventSystem.alreadySelecting)
                return false;

            eventSystem.SetSelectedGameObject(handler.gameObject);
            return eventSystem.currentSelectedGameObject == handler.gameObject;
        }

        private PanelEventHandler ResolvePanelEventHandler(IPanel panel)
        {
            if (cachedEventHandler != null && ReferenceEquals(cachedEventHandler.panel, panel))
                return cachedEventHandler;

            cachedEventHandler = null;
            PanelEventHandler[] handlers = FindObjectsByType<PanelEventHandler>();
            for (int i = 0; i < handlers.Length; i++)
            {
                if (ReferenceEquals(handlers[i].panel, panel))
                {
                    cachedEventHandler = handlers[i];
                    break;
                }
            }

            return cachedEventHandler;
        }

        private VisualElement ResolveFocusTarget(VisualElement root, bool rememberLast)
        {
            if (rememberLast && IsFocusableInside(root, lastFocusedElement))
                return lastFocusedElement;

            if (IsFocusableInside(root, firstSelectedRefTracker.Resolved))
                return firstSelectedRefTracker.Resolved;

            if (!string.IsNullOrEmpty(firstSelectedElementName))
            {
                VisualElement named = root.Q<VisualElement>(firstSelectedElementName);
                if (IsFocusableInside(root, named))
                    return named;
            }

            if (autoSelectFirstFocusable)
                return FindFirstFocusable(root);

            return null;
        }

        private void OnRootFocusOut(FocusOutEvent evt)
        {
            if (editingTextField != null)
            {
                if (evt.relatedTarget is not VisualElement next || !IsDescendantOrSelf(editingTextField, next))
                    EndTextFieldEdit(keepFocus: false, revert: false);
            }

            if (!trapFocus || !visibleState || view == null || !view.IsCurrent())
                return;

            VisualElement root = trackedRoot;
            if (root == null || root.panel == null)
                return;

            if (evt.relatedTarget is not VisualElement nextTarget)
                return;

            if (IsDescendantOrSelf(root, nextTarget))
                return;

            VisualElement fallback = ResolveFocusTarget(root, rememberLast: true) ?? FindFirstFocusable(root);
            if (fallback == null)
                return;

            int generation = ++focusGeneration;
            root.schedule.Execute(() =>
            {
                if (this == null || generation != focusGeneration || !visibleState || view == null || !view.IsCurrent())
                    return;

                if (IsFocusableInside(root, fallback))
                    fallback.Focus();
            });
        }

        private void OnRootFocusIn(FocusInEvent evt)
        {
            if (trackedRoot != null && evt.target is VisualElement focused && IsDescendantOrSelf(trackedRoot, focused))
            {
                lastFocusedElement = focused;
                EnsureEventSystemSelected(trackedRoot.panel);

                // Keep non-editing TextFields cleanly unselected when merely focused via navigation.
                if (
                    requireSubmitToEditTextFields
                    && FindManagedTextField(focused) is TextField tf
                    && tf != editingTextField
                )
                {
                    tf.SelectNone();
                    tf.schedule.Execute(() =>
                    {
                        if (this != null && tf != editingTextField)
                            tf.SelectNone();
                    });
                }
            }
        }

        private void BindPanelRootCallbacks(VisualElement root)
        {
            if (ReferenceEquals(trackedPanelRoot, root))
                return;

            DetachPanelRootCallbacks();
            trackedPanelRoot = root;
            if (trackedPanelRoot == null)
                return;

            trackedPanelRoot.RegisterCallback<NavigationMoveEvent>(OnPanelNavigationMove, TrickleDown.TrickleDown);
        }

        private void DetachPanelRootCallbacks()
        {
            if (trackedPanelRoot == null)
                return;

            trackedPanelRoot.UnregisterCallback<NavigationMoveEvent>(OnPanelNavigationMove, TrickleDown.TrickleDown);
            trackedPanelRoot = null;
        }

        private void OnPanelNavigationMove(NavigationMoveEvent evt)
        {
            if (!visibleState || view == null || !view.IsCurrent() || view.SelectNothing)
                return;

            VisualElement scope = ResolveFocusScopeRoot();
            if (scope == null || scope.panel == null)
                return;

            // If nothing inside this view's focus scope is focused (e.g. after clicking empty background), recover
            // focus to the remembered or first-selected control instead of letting UI Toolkit pick an arbitrary element.
            if (
                scope.panel.focusController?.focusedElement is not VisualElement focused
                || !IsDescendantOrSelf(scope, focused)
            )
            {
                scope.panel.focusController?.IgnoreEvent(evt);
                evt.StopPropagation();
                ApplyFocus(view.RememberLastSelected, selectNothing: false);
            }
        }

        private VisualElement ResolveFocusScopeRoot()
        {
            VisualElement own = ResolveRootElement();
            if (view != null && view.IsTab && view.Window != null && view.Window != view)
            {
                if (view.Window.TryGetComponent(out UIToolkitViewHost windowHost) && windowHost.RootElement != null)
                    return windowHost.RootElement;
            }

            return own;
        }

        private void SyncFocusInteractivity()
        {
            VisualElement root = ResolveRootElement();
            if (root == null)
            {
                RestoreSuppressedFocusables();
                return;
            }

            bool allowFocus = visibleState && (view == null || SentinalViewRouter.IsFocusWithin(view));
            if (allowFocus)
            {
                RestoreSuppressedFocusables();
                if (ShouldControlDisplayStyle())
                    root.pickingMode = PickingMode.Position;
                return;
            }

            if (ShouldControlDisplayStyle())
                root.pickingMode = PickingMode.Ignore;

            if (!visibleState || focusSuppressed)
                return;

            SuppressFocusableDescendants(root);
            focusSuppressed = true;
        }

        private void SuppressFocusableDescendants(VisualElement element)
        {
            if (element == null)
                return;

            if (element.focusable)
            {
                element.focusable = false;
                suppressedFocusables.Add(element);
            }

            int count = element.hierarchy.childCount;
            for (int i = 0; i < count; i++)
                SuppressFocusableDescendants(element.hierarchy[i]);
        }

        private void RestoreSuppressedFocusables()
        {
            if (!focusSuppressed && suppressedFocusables.Count == 0)
                return;

            for (int i = 0; i < suppressedFocusables.Count; i++)
            {
                if (suppressedFocusables[i] != null)
                    suppressedFocusables[i].focusable = true;
            }

            suppressedFocusables.Clear();
            focusSuppressed = false;
        }

        private void BindRootCallbacks(VisualElement root)
        {
            if (ReferenceEquals(trackedRoot, root))
                return;

            DetachRootCallbacks();
            trackedRoot = root;
            if (trackedRoot == null)
                return;

            trackedRoot.RegisterCallback<FocusInEvent>(OnRootFocusIn, TrickleDown.TrickleDown);
            trackedRoot.RegisterCallback<FocusOutEvent>(OnRootFocusOut, TrickleDown.TrickleDown);
            trackedRoot.RegisterCallback<NavigationMoveEvent>(OnRootNavigationMove, TrickleDown.TrickleDown);
            trackedRoot.RegisterCallback<NavigationSubmitEvent>(OnRootNavigationSubmit, TrickleDown.TrickleDown);
            trackedRoot.RegisterCallback<NavigationCancelEvent>(OnRootNavigationCancel, TrickleDown.TrickleDown);
            trackedRoot.RegisterCallback<PointerDownEvent>(OnRootPointerDown, TrickleDown.TrickleDown);
            trackedRoot.RegisterCallback<KeyDownEvent>(OnRootKeyDown, TrickleDown.TrickleDown);

            if (requireSubmitToEditTextFields)
                GateManagedTextFields(trackedRoot);
        }

        private void DetachRootCallbacks()
        {
            ReleaseManagedTextFields();
            if (trackedRoot == null)
                return;

            trackedRoot.UnregisterCallback<FocusInEvent>(OnRootFocusIn, TrickleDown.TrickleDown);
            trackedRoot.UnregisterCallback<FocusOutEvent>(OnRootFocusOut, TrickleDown.TrickleDown);
            trackedRoot.UnregisterCallback<NavigationMoveEvent>(OnRootNavigationMove, TrickleDown.TrickleDown);
            trackedRoot.UnregisterCallback<NavigationSubmitEvent>(OnRootNavigationSubmit, TrickleDown.TrickleDown);
            trackedRoot.UnregisterCallback<NavigationCancelEvent>(OnRootNavigationCancel, TrickleDown.TrickleDown);
            trackedRoot.UnregisterCallback<PointerDownEvent>(OnRootPointerDown, TrickleDown.TrickleDown);
            trackedRoot.UnregisterCallback<KeyDownEvent>(OnRootKeyDown, TrickleDown.TrickleDown);
            trackedRoot = null;
        }

        private void GateManagedTextFields(VisualElement root)
        {
            ReleaseManagedTextFields();
            if (root == null)
                return;

            CollectEditableTextFields(root);
        }

        private void CollectEditableTextFields(VisualElement element)
        {
            if (element is TextField tf && !tf.isReadOnly && tf != editingTextField && managedTextFields.Add(tf))
            {
                tf.selectAllOnFocus = false;
                tf.isReadOnly = true;
                tf.SelectNone();
            }

            int count = element.hierarchy.childCount;
            for (int i = 0; i < count; i++)
                CollectEditableTextFields(element.hierarchy[i]);
        }

        private void ReleaseManagedTextFields()
        {
            EndTextFieldEdit(keepFocus: false, revert: false);
            foreach (TextField tf in managedTextFields)
            {
                if (tf != null)
                {
                    tf.RemoveFromClassList(TextFieldEditingClassName);
                    tf.isReadOnly = false;
                }
            }

            managedTextFields.Clear();
        }

        private void BeginTextFieldEdit(TextField tf, bool selectAll)
        {
            if (tf == null || !managedTextFields.Contains(tf) || !tf.enabledInHierarchy)
                return;

            if (editingTextField != null && editingTextField != tf)
                EndTextFieldEdit(keepFocus: false, revert: false);

            editingTextField = tf;
            editingTextFieldOriginalValue = tf.value ?? string.Empty;
            tf.isReadOnly = false;
            tf.AddToClassList(TextFieldEditingClassName);
            tf.Focus();

            if (selectAll)
            {
                tf.SelectAll();
                tf.schedule.Execute(() =>
                {
                    if (this != null && editingTextField == tf)
                        tf.SelectAll();
                });
            }
        }

        private void EndTextFieldEdit(bool keepFocus, bool revert)
        {
            if (editingTextField == null)
                return;

            TextField tf = editingTextField;
            string original = editingTextFieldOriginalValue;
            editingTextField = null;
            editingTextFieldOriginalValue = null;
            lastEndEditFrame = Time.frameCount;

            if (revert)
                tf.value = original ?? string.Empty;

            tf.RemoveFromClassList(TextFieldEditingClassName);
            if (managedTextFields.Contains(tf))
                tf.isReadOnly = true;
            tf.SelectNone();

            if (keepFocus)
            {
                tf.Focus();
                tf.SelectNone();
            }
        }

        private void OnRootNavigationSubmit(NavigationSubmitEvent evt)
        {
            if (!requireSubmitToEditTextFields || evt.target is not VisualElement targetEl)
                return;

            TextField tf = FindManagedTextField(targetEl);
            if (tf == null)
                return;

            // Avoid re-entering edit mode on the same frame that KeyDown(Return) just confirmed & exited.
            if (lastEndEditFrame == Time.frameCount)
            {
                evt.StopPropagation();
                return;
            }

            if (editingTextField == tf)
            {
                if (!tf.multiline)
                {
                    EndTextFieldEdit(keepFocus: true, revert: false);
                    evt.StopPropagation();
                }

                return;
            }

            BeginTextFieldEdit(tf, selectAll: true);
            evt.StopPropagation();
        }

        private void OnRootNavigationCancel(NavigationCancelEvent evt)
        {
            if (editingTextField != null)
            {
                EndTextFieldEdit(keepFocus: true, revert: true);
                lastCancelEditFrame = Time.frameCount;
                evt.StopPropagation();
                return;
            }

            if (evt.target is SpinnerElement sp && sp.IsEditing)
                lastCancelEditFrame = Time.frameCount;
        }

        private void OnRootPointerDown(PointerDownEvent evt)
        {
            if (!requireSubmitToEditTextFields || evt.target is not VisualElement targetEl)
                return;

            TextField tf = FindManagedTextField(targetEl);
            if (tf != null)
            {
                if (editingTextField != tf)
                    BeginTextFieldEdit(tf, selectAll: true);
            }
            else if (editingTextField != null)
            {
                EndTextFieldEdit(keepFocus: false, revert: false);
            }
        }

        private void OnRootKeyDown(KeyDownEvent evt)
        {
            if (editingTextField == null)
                return;

            if (evt.keyCode == KeyCode.Escape)
            {
                EndTextFieldEdit(keepFocus: true, revert: true);
                lastCancelEditFrame = Time.frameCount;
                evt.StopPropagation();
            }
            else if (
                !editingTextField.multiline && (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
            )
            {
                EndTextFieldEdit(keepFocus: true, revert: false);
                evt.StopPropagation();
            }
        }

        private TextField FindManagedTextField(VisualElement element)
        {
            VisualElement cursor = element;
            while (cursor != null)
            {
                if (cursor is TextField tf && managedTextFields.Contains(tf))
                    return tf;
                cursor = cursor.hierarchy.parent;
            }

            return null;
        }

        private void OnRootNavigationMove(NavigationMoveEvent evt)
        {
            if (editingTextField != null)
            {
                // Keep focus locked inside the actively edited TextField until Submit/Cancel/Blur.
                trackedRoot?.panel?.focusController?.IgnoreEvent(evt);
                evt.StopPropagation();
                return;
            }

            if (!IsEditingText())
                return;

            // Let letter keys (e.g. WASD bound to UI/Navigate) type into TextFields instead of moving focus out.
            if (IsLetterKeyDrivingNavigation())
            {
                trackedRoot?.panel?.focusController?.IgnoreEvent(evt);
                evt.StopPropagation();
                return;
            }

            // Unity's inner TextElement swallows Up/Down even on single-line TextFields, trapping keyboard/gamepad
            // navigation when Submit-to-edit is disabled. Redirect Up/Down to the outer TextField.
            if (
                (
                    evt.direction == NavigationMoveEvent.Direction.Up
                    || evt.direction == NavigationMoveEvent.Direction.Down
                )
                && evt.target is VisualElement targetEl
                && targetEl is not TextField
                && FindSingleLineTextField(targetEl) is TextField singleLineField
                && singleLineField.panel != null
            )
            {
                evt.StopImmediatePropagation();
                using NavigationMoveEvent redirected = NavigationMoveEvent.GetPooled(evt.direction);
                redirected.target = singleLineField;
                singleLineField.panel.visualTree.SendEvent(redirected);
            }
        }

        private static TextField FindSingleLineTextField(VisualElement element)
        {
            VisualElement cursor = element;
            while (cursor != null)
            {
                if (cursor is TextField tf)
                    return !tf.multiline ? tf : null;
                cursor = cursor.hierarchy.parent;
            }

            return null;
        }

        private static bool IsLetterKeyDrivingNavigation()
        {
#if ENABLE_INPUT_SYSTEM
            UnityEngine.InputSystem.Keyboard kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null)
                return false;

            if (
                kb.upArrowKey.isPressed
                || kb.downArrowKey.isPressed
                || kb.leftArrowKey.isPressed
                || kb.rightArrowKey.isPressed
            )
                return false;

            return kb.wKey.isPressed || kb.aKey.isPressed || kb.sKey.isPressed || kb.dKey.isPressed;
#else
            return false;
#endif
        }

        private void RegisterReloadCallback()
        {
            PanelRenderer renderer = ResolvePanelRenderer();
            if (renderer != null)
                EnsureReloadCallbackRegistered(renderer);
        }

        private void EnsureReloadCallbackRegistered(PanelRenderer renderer)
        {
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

        private PanelRenderer ResolvePanelRenderer()
        {
            if (panelRenderer != null)
                return panelRenderer;

            if (containerElement != null && containerElement.panelRenderer != null)
            {
                panelRenderer = containerElement.panelRenderer;
                return panelRenderer;
            }

            if (TryGetComponent(out PanelRenderer ownRenderer))
            {
                panelRenderer = ownRenderer;
                return panelRenderer;
            }

            if (HasContainerTarget())
                panelRenderer = GetComponentInParent<PanelRenderer>(true);

            return panelRenderer;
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

        private void HandleContainerReferenceChanged(VisualElement resolved)
        {
            if (ReferenceEquals(trackedRoot, resolved))
                return;

            RestoreSuppressedFocusables();
            BindRootCallbacks(resolved);

            if (resolved != null && ShouldControlDisplayStyle())
                ApplyDisplayStyle(resolved, visibleState);

            if (resolved != null && visibleState && requireSubmitToEditTextFields)
                CollectEditableTextFields(resolved);

            SyncFocusInteractivity();

            if (visibleState && view != null && view.IsCurrent())
                ApplyFocus(view.RememberLastSelected, view.SelectNothing);

            RootReloaded?.Invoke(resolved);
        }

        private void SyncInitialVisibility()
        {
            if (view == null)
                TryGetComponent(out view);

            if (view == null)
                return;

            if (!initialSyncDone)
            {
                if (view.State == ViewState.Closed)
                    SetVisible(false);
                return;
            }

            SetVisible(visibleState);
        }

        private static void ApplyDisplayStyle(VisualElement root, bool visible)
        {
            root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            root.pickingMode = visible ? PickingMode.Position : PickingMode.Ignore;
            root.SetEnabled(visible);
        }

        private static bool IsFocusableInside(VisualElement root, VisualElement candidate)
        {
            if (candidate == null || candidate.panel == null)
                return false;

            if (!IsDescendantOrSelf(root, candidate))
                return false;

            return candidate.canGrabFocus
                && candidate.enabledInHierarchy
                && candidate.resolvedStyle.display != DisplayStyle.None
                && candidate.resolvedStyle.visibility == Visibility.Visible;
        }

        private static VisualElement FindFirstFocusable(VisualElement root)
        {
            if (root == null)
                return null;

            if (IsFocusableInside(root, root))
                return root;

            int count = root.hierarchy.childCount;
            for (int i = 0; i < count; i++)
            {
                VisualElement match = FindFirstFocusable(root.hierarchy[i]);
                if (match != null)
                    return match;
            }

            return null;
        }

        private static bool IsDescendantOrSelf(VisualElement ancestor, VisualElement candidate)
        {
            VisualElement cursor = candidate;
            while (cursor != null)
            {
                if (ReferenceEquals(cursor, ancestor))
                    return true;
                cursor = cursor.hierarchy.parent;
            }

            return false;
        }

        private static bool IsEditableTextFocusable(Focusable focused) => IsEditableTextFocusable(focused, 0);

        private static bool IsEditableTextFocusable(Focusable focused, int depth)
        {
            if (focused is ITextEdition directEdition && !directEdition.isReadOnly)
                return true;

            if (depth >= 3 || focused is not VisualElement element || !element.delegatesFocus)
                return false;

            int count = element.hierarchy.childCount;
            for (int i = 0; i < count; i++)
            {
                if (IsEditableTextFocusable(element.hierarchy[i], depth + 1))
                    return true;
            }

            return false;
        }

        private void Awake()
        {
            TryGetComponent(out view);
            SyncInitialVisibility();
        }

        private void OnEnable()
        {
            SentinalViewRouter.Changed += SyncFocusInteractivity;
            containerRefTracker.Bind(containerElement, HandleContainerReferenceChanged);
            firstSelectedRefTracker.Bind(firstSelectedElement);
            RegisterReloadCallback();
            SyncInitialVisibility();
            SyncFocusInteractivity();
        }

        private void OnDisable()
        {
            SentinalViewRouter.Changed -= SyncFocusInteractivity;
            focusGeneration++;
            RestoreSuppressedFocusables();
            containerRefTracker.Unbind();
            firstSelectedRefTracker.Unbind();
            UnregisterReloadCallback();
            DetachPanelRootCallbacks();
            DetachRootCallbacks();
        }

        private void OnDestroy()
        {
            SentinalViewRouter.Changed -= SyncFocusInteractivity;
            focusGeneration++;
            RestoreSuppressedFocusables();
            containerRefTracker.Unbind();
            firstSelectedRefTracker.Unbind();
            UnregisterReloadCallback();
            DetachPanelRootCallbacks();
            DetachRootCallbacks();
        }
    }
}
