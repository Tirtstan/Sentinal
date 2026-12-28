using System;
using System.Collections.Generic;
using Sentinal.InputSystem;
using Sentinal.InputSystem.Components;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Sentinal.UIToolkit
{
    /// <summary>
    /// Pairs UI Toolkit tab elements with nested <see cref="SentinalView"/> panels inside a
    /// <see cref="UIToolkitViewHost"/>. Marks each tab panel with <see cref="SentinalView.IsTab"/> so Back passes
    /// through to the owning window, disables navigation focus on tab buttons by default to encourage
    /// Previous/Next tab input actions, and implements <see cref="ISentinalTabContainer"/> for Sentinal Monitor.
    /// </summary>
    [AddComponentMenu("Sentinal/UI Toolkit/UI Toolkit Tabbed View")]
    [RequireComponent(typeof(UIToolkitViewHost))]
    [DisallowMultipleComponent]
    public sealed class UIToolkitTabbedView : ViewPlayerComponent, ISentinalTabContainer
    {
        [Serializable]
        public struct TabBinding
        {
            [Tooltip("Optional Unity 6.7 VisualElementReference for the clickable tab element.")]
            public VisualElementReference TabElement;

            [Tooltip("Fallback UXML name of the clickable tab element when TabElement is not assigned.")]
            public string TabElementName;

            [Tooltip("Nested SentinalView panel opened when this tab is selected.")]
            public SentinalView Panel;
        }

        [Header("Tabs")]
        [SerializeField]
        [Tooltip("Ordered tab elements paired 1:1 with nested SentinalView panels.")]
        private TabBinding[] tabs = Array.Empty<TabBinding>();

        [SerializeField]
        [Tooltip("USS class toggled on the currently selected tab element.")]
        private string activeTabClassName = "sentinal-tab--active";

        [SerializeField]
        [Tooltip("Reopen the last selected tab when the window opens again instead of the first available tab.")]
        private bool rememberLastTab = true;

        [SerializeField]
        [Tooltip(
            "Allow keyboard/gamepad directional navigation to focus tab buttons. Disabled by default so tabs switch via Previous/Next tab actions and pointer clicks."
        )]
        private bool allowTabNavigationFocus;

        [Header("Shoulder Navigation (Optional)")]
        [SerializeField]
        [Tooltip("Action that moves to the previous available tab (for example LB / Q).")]
        private InputActionSelector previousTabAction = new("PreviousTab");

        [SerializeField]
        [Tooltip("Action that moves to the next available tab (for example RB / E).")]
        private InputActionSelector nextTabAction = new("NextTab");

        private readonly List<VisualElementActivationHandle> boundHandles = new();
        private readonly List<VisualElementReferenceTracker> refTrackers = new();
        private readonly List<SentinalView> panelCache = new();
        private UIToolkitViewHost host;
        private SentinalView owner;
        private int activeIndex = -1;
        private int lastSelectedIndex = -1;
        private InputAction boundPrevious;
        private InputAction boundNext;

        public int ActiveIndex => activeIndex;

        SentinalView ISentinalTabContainer.Owner => owner;
        int ISentinalTabContainer.CurrentTabIndex => activeIndex;
        int ISentinalTabContainer.DefaultTabIndex => FindFirstAvailableTab();
        IReadOnlyList<SentinalView> ISentinalTabContainer.TabPanels
        {
            get
            {
                panelCache.Clear();
                if (tabs != null)
                {
                    for (int i = 0; i < tabs.Length; i++)
                        panelCache.Add(tabs[i].Panel);
                }

                return panelCache;
            }
        }

        public bool AllowTabNavigationFocus
        {
            get => allowTabNavigationFocus;
            set
            {
                if (allowTabNavigationFocus == value)
                    return;

                allowTabNavigationFocus = value;
                if (isActiveAndEnabled)
                    BindTabElements();
            }
        }

        public event Action<int> TabChanged;

        /// <summary>Configures tab bindings from code or tests.</summary>
        public void ConfigureTabs(TabBinding[] bindings, string activeClass = "sentinal-tab--active")
        {
            UnbindTabElements();
            tabs = bindings ?? Array.Empty<TabBinding>();
            activeTabClassName = activeClass ?? string.Empty;
            MarkPanelsAsTabs();
            if (isActiveAndEnabled)
                BindTabElements();
        }

        public bool SelectTab(int index)
        {
            if (tabs == null || index < 0 || index >= tabs.Length)
                return false;

            SentinalView panel = tabs[index].Panel;
            if (panel == null || !IsTabAvailable(index))
                return false;

            if (activeIndex == index && panel.IsOpen)
            {
                RefreshTabClasses();
                return true;
            }

            if (activeIndex >= 0 && activeIndex < tabs.Length)
            {
                SentinalView previous = tabs[activeIndex].Panel;
                if (previous != null && previous != panel && previous.IsOpen)
                    previous.Close();
            }

            activeIndex = index;
            lastSelectedIndex = index;

            bool opened = panel.IsPlayerView ? panel.Open(Player) : panel.Open();
            RefreshTabClasses();
            if (opened)
                TabChanged?.Invoke(activeIndex);
            return opened;
        }

        public bool StepTab(int delta)
        {
            if (tabs == null || tabs.Length == 0 || delta == 0)
                return false;

            int start = activeIndex >= 0 ? activeIndex : 0;
            for (int step = 1; step <= tabs.Length; step++)
            {
                int candidate = ((start + delta * step) % tabs.Length + tabs.Length) % tabs.Length;
                if (candidate != activeIndex && IsTabAvailable(candidate))
                    return SelectTab(candidate);
            }

            return false;
        }

        private bool IsTabAvailable(int index)
        {
            TabBinding binding = tabs[index];
            if (binding.Panel == null)
                return false;

            VisualElement tabElement = ResolveTabElement(index);
            if (tabElement == null)
                return true;

            return tabElement.enabledSelf && tabElement.resolvedStyle.display != DisplayStyle.None;
        }

        private VisualElement ResolveTabElement(int index)
        {
            if (tabs == null || index < 0 || index >= tabs.Length)
                return null;

            TabBinding binding = tabs[index];
            if (VisualElementReferenceTracker.IsAssigned(binding.TabElement))
                return index < refTrackers.Count ? refTrackers[index].Resolved : null;

            if (string.IsNullOrEmpty(binding.TabElementName))
                return null;

            VisualElement root = host != null ? host.RootElement : null;
            return root?.Q<VisualElement>(binding.TabElementName);
        }

        private void BindTabElements()
        {
            UnbindTabElements();
            if (tabs == null || host == null)
                return;

            for (int i = 0; i < tabs.Length; i++)
            {
                var tracker = new VisualElementReferenceTracker();
                refTrackers.Add(tracker);
                if (VisualElementReferenceTracker.IsAssigned(tabs[i].TabElement))
                    tracker.Bind(tabs[i].TabElement, _ => BindElementHandlers());
            }

            BindElementHandlers();
        }

        private void BindElementHandlers()
        {
            for (int i = 0; i < boundHandles.Count; i++)
                boundHandles[i].Unsubscribe();
            boundHandles.Clear();

            if (tabs == null)
                return;

            for (int i = 0; i < tabs.Length; i++)
            {
                VisualElement element = ResolveTabElement(i);
                if (element == null)
                    continue;

                element.focusable = allowTabNavigationFocus;
                int capturedIndex = i;
                boundHandles.Add(VisualElementActivationHandle.Subscribe(element, () => SelectTab(capturedIndex)));
            }

            RefreshTabClasses();
        }

        private void UnbindTabElements()
        {
            for (int i = 0; i < boundHandles.Count; i++)
                boundHandles[i].Unsubscribe();
            boundHandles.Clear();

            for (int i = 0; i < refTrackers.Count; i++)
                refTrackers[i].Unbind();
            refTrackers.Clear();
        }

        private void RefreshTabClasses()
        {
            if (string.IsNullOrEmpty(activeTabClassName) || tabs == null)
                return;

            for (int i = 0; i < tabs.Length; i++)
            {
                VisualElement element = ResolveTabElement(i);
                if (element != null)
                    element.EnableInClassList(activeTabClassName, i == activeIndex);
            }
        }

        private void MarkPanelsAsTabs()
        {
            if (tabs == null)
                return;

            for (int i = 0; i < tabs.Length; i++)
            {
                if (tabs[i].Panel != null)
                    tabs[i].Panel.IsTab = true;
            }
        }

        private void HandleOwnerOpened()
        {
            BindTabElements();
            int initial =
                rememberLastTab && lastSelectedIndex >= 0 && IsTabAvailable(lastSelectedIndex)
                    ? lastSelectedIndex
                    : FindFirstAvailableTab();
            if (initial >= 0)
                SelectTab(initial);
        }

        private int FindFirstAvailableTab()
        {
            if (tabs == null)
                return -1;

            for (int i = 0; i < tabs.Length; i++)
                if (IsTabAvailable(i))
                    return i;
            return -1;
        }

        private void SubscribeActions(PlayerInput player)
        {
            UnsubscribeActions();
            if (player == null || player.actions == null)
                return;

            boundPrevious =
                previousTabAction != null && previousTabAction.IsValid() ? previousTabAction.FindAction(player) : null;
            if (boundPrevious != null)
                boundPrevious.performed += OnPreviousPerformed;

            boundNext = nextTabAction != null && nextTabAction.IsValid() ? nextTabAction.FindAction(player) : null;
            if (boundNext != null)
                boundNext.performed += OnNextPerformed;
        }

        private void UnsubscribeActions()
        {
            if (boundPrevious != null)
                boundPrevious.performed -= OnPreviousPerformed;
            if (boundNext != null)
                boundNext.performed -= OnNextPerformed;
            boundPrevious = null;
            boundNext = null;
        }

        private void OnPreviousPerformed(InputAction.CallbackContext context)
        {
            if (CanSwitchTabs(context.action))
                StepTab(-1);
        }

        private void OnNextPerformed(InputAction.CallbackContext context)
        {
            if (CanSwitchTabs(context.action))
                StepTab(1);
        }

        private bool CanSwitchTabs(InputAction action)
        {
            if (owner == null || !owner.IsShown || !SentinalViewRouter.IsFocusWithin(owner))
                return false;

            if (host != null && host.HasActiveEdit)
                return false;

            return owner.CanProcessInput(action);
        }

        private void Awake()
        {
            TryGetComponent(out host);
            TryGetComponent(out owner);
            MarkPanelsAsTabs();
        }

        private void HandleHostRootReloaded(VisualElement _) => BindTabElements();

        protected override void OnEnable()
        {
            base.OnEnable();
            if (owner != null)
                owner.Opened += HandleOwnerOpened;
            if (host != null)
                host.RootReloaded += HandleHostRootReloaded;
            BindTabElements();
            if (owner != null && owner.IsShown)
                HandleOwnerOpened();
            SubscribeActions(Player);
        }

        protected override void OnDisable()
        {
            if (owner != null)
                owner.Opened -= HandleOwnerOpened;
            if (host != null)
                host.RootReloaded -= HandleHostRootReloaded;
            UnsubscribeActions();
            UnbindTabElements();
            base.OnDisable();
        }

        protected override void OnPlayerChanged(PlayerInput previous, PlayerInput current) => SubscribeActions(current);
    }
}
