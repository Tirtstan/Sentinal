using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Sentinal.UIToolkit
{
    /// <summary>
    /// Plain-C# focus scope owned by a <see cref="UIToolkitViewHost"/>. Manages initial/remembered focus,
    /// navigate-to-recover, modal focus trapping, and background focus suppression (only when multiple hosts
    /// share the same <see cref="IPanel"/>; dedicated per-layer panels isolate focus structurally with zero
    /// <c>focusable</c> rewriting).
    /// </summary>
    internal sealed class UIToolkitFocusScope
    {
        private readonly PanelEventSystemBridge eventSystemBridge = new();
        private readonly List<VisualElement> suppressedFocusables = new();

        private VisualElement trackedRoot;
        private VisualElement trackedPanelRoot;
        private VisualElement lastFocusedElement;
        private Func<VisualElement> resolveScopeRoot;
        private Func<bool> isActiveViewFocused;
        private Func<bool> isTrapEnabled;
        private Func<bool> isViewVisible;
        private Action onRecoverFocus;
        private bool focusSuppressed;
        private int focusGeneration;

        public VisualElement LastFocusedElement => lastFocusedElement;

        public void Configure(
            Func<VisualElement> scopeRootResolver,
            Func<bool> activeViewFocusedCheck,
            Func<bool> trapEnabledCheck,
            Func<bool> viewVisibleCheck,
            Action recoverFocusAction
        )
        {
            resolveScopeRoot = scopeRootResolver;
            isActiveViewFocused = activeViewFocusedCheck;
            isTrapEnabled = trapEnabledCheck;
            isViewVisible = viewVisibleCheck;
            onRecoverFocus = recoverFocusAction;
        }

        public void Attach(VisualElement root, VisualElement panelRoot)
        {
            Detach();
            trackedRoot = root;
            trackedPanelRoot = panelRoot;
            eventSystemBridge.ClearCache();

            if (trackedRoot != null)
            {
                trackedRoot.RegisterCallback<FocusInEvent>(OnFocusIn, TrickleDown.TrickleDown);
                trackedRoot.RegisterCallback<FocusOutEvent>(OnFocusOut, TrickleDown.TrickleDown);
                trackedRoot.RegisterCallback<NavigationMoveEvent>(OnNavigationMove);
            }

            if (trackedPanelRoot != null)
                trackedPanelRoot.RegisterCallback<NavigationMoveEvent>(OnPanelNavigationMove, TrickleDown.TrickleDown);
        }

        public void Detach()
        {
            RestoreSuppressedFocusables();
            focusGeneration++;

            if (trackedRoot != null)
            {
                trackedRoot.UnregisterCallback<FocusInEvent>(OnFocusIn, TrickleDown.TrickleDown);
                trackedRoot.UnregisterCallback<FocusOutEvent>(OnFocusOut, TrickleDown.TrickleDown);
                trackedRoot.UnregisterCallback<NavigationMoveEvent>(OnNavigationMove);
                trackedRoot = null;
            }

            if (trackedPanelRoot != null)
            {
                trackedPanelRoot.UnregisterCallback<NavigationMoveEvent>(
                    OnPanelNavigationMove,
                    TrickleDown.TrickleDown
                );
                trackedPanelRoot = null;
            }

            eventSystemBridge.ClearCache();
        }

        public void ClearMemory() => lastFocusedElement = null;

        public bool HasFocusedElement()
        {
            if (isViewVisible == null || !isViewVisible())
                return false;

            VisualElement scope = resolveScopeRoot?.Invoke();
            if (scope == null || scope.panel == null)
                return false;

            FocusController focusController = scope.panel.focusController;
            if (focusController?.focusedElement is not VisualElement focused || !IsDescendantOrSelf(scope, focused))
                return false;

            return eventSystemBridge.IsSelectedFor(scope.panel);
        }

        public void ApplyFocus(VisualElement firstSelected, bool autoSelectFirst, bool rememberLast, bool selectNothing)
        {
            VisualElement root = trackedRoot;
            if (root == null)
                return;

            RestoreSuppressedFocusables();

            if (selectNothing)
            {
                BlurInside(root);
                return;
            }

            VisualElement target = ResolveTarget(root, firstSelected, autoSelectFirst, rememberLast);
            if (target == null)
            {
                BlurInside(root);
                return;
            }

            FocusElement(root, target);
        }

        public void SaveFocus()
        {
            VisualElement scope = resolveScopeRoot?.Invoke();
            if (scope == null || scope.panel == null)
                return;

            if (scope.panel.focusController?.focusedElement is VisualElement focused && IsDescendantOrSelf(scope, focused))
                lastFocusedElement = focused;
        }

        /// <summary>
        /// Only suppresses focusable descendants when another host shares the same <see cref="IPanel"/>.
        /// Dedicated per-layer panels isolate focus structurally via <see cref="PanelEventHandler"/>.
        /// </summary>
        public void SyncSharedPanelSuppression(bool shouldSuppress)
        {
            if (!shouldSuppress)
            {
                RestoreSuppressedFocusables();
                return;
            }

            if (trackedRoot == null || focusSuppressed)
                return;

            focusSuppressed = true;
            SuppressFocusablesRecursive(trackedRoot);
        }

        private void FocusElement(VisualElement root, VisualElement target)
        {
            int generation = ++focusGeneration;

            bool ApplyNow()
            {
                if (generation != focusGeneration || target == null || target.panel == null || !IsFocusable(target))
                    return true;

                bool selected = eventSystemBridge.TrySelect(target.panel);
                target.Focus();
                return selected;
            }

            if (ApplyNow())
                return;

            // Deterministic one-tick deferral when PanelEventHandler attaches on the first frame after panel load.
            int attempts = 0;
            root.schedule.Execute(() =>
            {
                attempts++;
                if (ApplyNow() || attempts >= 2)
                    return;

                root.schedule.Execute(() => ApplyNow());
            });
        }

        private VisualElement ResolveTarget(
            VisualElement root,
            VisualElement firstSelected,
            bool autoSelectFirst,
            bool rememberLast
        )
        {
            if (rememberLast && lastFocusedElement != null && IsDescendantOrSelf(root, lastFocusedElement) && IsFocusable(lastFocusedElement))
                return lastFocusedElement;

            if (firstSelected != null && IsDescendantOrSelf(root, firstSelected) && IsFocusable(firstSelected))
                return firstSelected;

            if (autoSelectFirst)
                return FindFirstFocusable(root);

            return null;
        }

        private void OnFocusIn(FocusInEvent evt)
        {
            if (evt.target is VisualElement target && trackedRoot != null && IsDescendantOrSelf(trackedRoot, target))
                lastFocusedElement = target;
        }

        private void OnFocusOut(FocusOutEvent evt)
        {
            if (isTrapEnabled == null || !isTrapEnabled() || isActiveViewFocused == null || !isActiveViewFocused())
                return;

            VisualElement scope = resolveScopeRoot?.Invoke();
            if (scope == null || evt.relatedTarget == null)
                return;

            if (evt.relatedTarget is VisualElement next && !IsDescendantOrSelf(scope, next))
            {
                VisualElement restore =
                    lastFocusedElement != null && IsDescendantOrSelf(scope, lastFocusedElement) && IsFocusable(lastFocusedElement)
                        ? lastFocusedElement
                        : FindFirstFocusable(scope);

                if (restore != null)
                    scope.schedule.Execute(() =>
                    {
                        if (isActiveViewFocused() && IsFocusable(restore))
                            restore.Focus();
                    });
            }
        }

        private void OnNavigationMove(NavigationMoveEvent evt)
        {
            if (isTrapEnabled == null || !isTrapEnabled() || isActiveViewFocused == null || !isActiveViewFocused())
                return;

            VisualElement scope = resolveScopeRoot?.Invoke();
            if (scope == null || scope.panel == null)
                return;

            if (scope.panel.focusController?.focusedElement is not VisualElement current || !IsDescendantOrSelf(scope, current))
                return;

            // Keep focus from moving into an unrelated element outside this view's scope when trapped.
            if (evt.target is VisualElement target && !IsDescendantOrSelf(scope, target))
            {
                scope.panel.focusController.IgnoreEvent(evt);
                evt.StopPropagation();
            }
        }

        private void OnPanelNavigationMove(NavigationMoveEvent evt)
        {
            if (isActiveViewFocused == null || !isActiveViewFocused())
                return;

            VisualElement scope = resolveScopeRoot?.Invoke();
            if (scope == null || scope.panel == null)
                return;

            if (scope.panel.focusController?.focusedElement is not VisualElement focused || !IsDescendantOrSelf(scope, focused))
            {
                scope.panel.focusController?.IgnoreEvent(evt);
                evt.StopPropagation();
                onRecoverFocus?.Invoke();
            }
        }

        private void SuppressFocusablesRecursive(VisualElement element)
        {
            if (element.focusable)
            {
                element.focusable = false;
                suppressedFocusables.Add(element);
            }

            int count = element.hierarchy.childCount;
            for (int i = 0; i < count; i++)
                SuppressFocusablesRecursive(element.hierarchy[i]);
        }

        private void RestoreSuppressedFocusables()
        {
            if (!focusSuppressed)
                return;

            for (int i = 0; i < suppressedFocusables.Count; i++)
                suppressedFocusables[i].focusable = true;

            suppressedFocusables.Clear();
            focusSuppressed = false;
        }

        private static void BlurInside(VisualElement root)
        {
            if (root?.panel?.focusController?.focusedElement is VisualElement focused && IsDescendantOrSelf(root, focused))
                focused.Blur();
        }

        public static bool IsDescendantOrSelf(VisualElement ancestor, VisualElement candidate)
        {
            VisualElement current = candidate;
            while (current != null)
            {
                if (ReferenceEquals(current, ancestor))
                    return true;
                current = current.hierarchy.parent;
            }

            return false;
        }

        public static bool IsFocusable(VisualElement element) =>
            element != null
            && element.focusable
            && element.canGrabFocus
            && element.enabledInHierarchy
            && element.style.display != DisplayStyle.None;

        public static VisualElement FindFirstFocusable(VisualElement root)
        {
            if (root == null)
                return null;

            if (IsFocusable(root))
                return root;

            int count = root.hierarchy.childCount;
            for (int i = 0; i < count; i++)
            {
                VisualElement found = FindFirstFocusable(root.hierarchy[i]);
                if (found != null)
                    return found;
            }

            return null;
        }
    }
}
