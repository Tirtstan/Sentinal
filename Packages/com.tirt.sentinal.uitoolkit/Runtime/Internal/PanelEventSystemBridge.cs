using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UIElements;

namespace Sentinal.UIToolkit
{
    /// <summary>
    /// Internal bridge keeping Unity's <see cref="EventSystem"/> selected object synchronized with the active
    /// UI Toolkit <see cref="PanelEventHandler"/> so keyboard and gamepad navigation work without a prior mouse click.
    /// Uses an O(1) fast path via <see cref="EventSystem.currentSelectedGameObject"/> and caches the resolved handler
    /// per <see cref="IPanel"/> so lookup happens at most once per panel lifetime.
    /// </summary>
    internal sealed class PanelEventSystemBridge
    {
        private PanelEventHandler cachedHandler;

        public void ClearCache() => cachedHandler = null;

        public bool IsSelectedFor(IPanel panel)
        {
            if (panel == null)
                return false;

            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
                return true;

            GameObject selected = eventSystem.currentSelectedGameObject;
            if (selected == null)
                return false;

            if (cachedHandler != null && cachedHandler.panel == panel)
                return selected == cachedHandler.gameObject;

            if (selected.TryGetComponent(out PanelEventHandler activeHandler) && activeHandler.panel == panel)
            {
                cachedHandler = activeHandler;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Ensures <see cref="EventSystem.current"/> selects the <see cref="PanelEventHandler"/> for
        /// <paramref name="panel"/>. Returns true when selected (or no EventSystem exists), false if the handler
        /// is not yet attached or EventSystem is currently mid-selection.
        /// </summary>
        public bool TrySelect(IPanel panel)
        {
            if (panel == null)
                return false;

            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
                return true;

            PanelEventHandler handler = ResolveHandler(panel, eventSystem);
            if (handler == null)
                return false;

            if (eventSystem.currentSelectedGameObject == handler.gameObject)
                return true;

            if (eventSystem.alreadySelecting)
                return false;

            eventSystem.SetSelectedGameObject(handler.gameObject);
            return true;
        }

        private PanelEventHandler ResolveHandler(IPanel panel, EventSystem eventSystem)
        {
            if (cachedHandler != null && cachedHandler.panel == panel)
                return cachedHandler;

            GameObject selected = eventSystem.currentSelectedGameObject;
            if (selected != null && selected.TryGetComponent(out PanelEventHandler activeHandler) && activeHandler.panel == panel)
            {
                cachedHandler = activeHandler;
                return cachedHandler;
            }

            cachedHandler = null;
            // Unity creates PanelEventHandlers as top-level runtime GameObjects; cache once per panel lifetime.
            PanelEventHandler[] handlers = Object.FindObjectsByType<PanelEventHandler>(FindObjectsInactive.Exclude);
            for (int i = 0; i < handlers.Length; i++)
            {
                PanelEventHandler candidate = handlers[i];
                if (candidate != null && candidate.panel == panel)
                {
                    cachedHandler = candidate;
                    return cachedHandler;
                }
            }

            return null;
        }
    }
}
