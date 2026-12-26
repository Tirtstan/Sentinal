using System;
using UnityEngine.UIElements;

namespace Sentinal.UIToolkit
{
    /// <summary>
    /// Tracks a serialized Unity 6.7 <see cref="VisualElementReference"/> across live reloads so Sentinal components
    /// can accept drag-and-drop Inspector references while keeping string element-name lookup for dynamic/test UI.
    /// </summary>
    internal sealed class VisualElementReferenceTracker
    {
        private VisualElementReference boundReference;
        private VisualElement resolvedElement;
        private Action<VisualElement> onChanged;

        public VisualElement Resolved => resolvedElement;

        public static bool IsAssigned(VisualElementReference reference) =>
            reference != null && reference.panelRenderer != null && reference.authoringPath.path is { Length: > 0 };

        public void Bind(VisualElementReference reference, Action<VisualElement> changedCallback = null)
        {
            Unbind();
            onChanged = changedCallback;
            if (!IsAssigned(reference))
                return;

            boundReference = reference;
            boundReference.RegisterReferenceResolvedCallback(HandleResolved);
            boundReference.RegisterReferenceUnloadedCallback(HandleUnloaded);
        }

        public void Unbind()
        {
            if (boundReference != null)
            {
                boundReference.UnregisterReferenceResolvedCallback(HandleResolved);
                boundReference.UnregisterReferenceUnloadedCallback(HandleUnloaded);
                boundReference = null;
            }

            resolvedElement = null;
            onChanged = null;
        }

        private void HandleResolved(VisualElement element)
        {
            resolvedElement = element;
            onChanged?.Invoke(element);
        }

        private void HandleUnloaded(VisualElement element)
        {
            if (!ReferenceEquals(resolvedElement, element))
                return;

            resolvedElement = null;
            onChanged?.Invoke(null);
        }
    }
}
