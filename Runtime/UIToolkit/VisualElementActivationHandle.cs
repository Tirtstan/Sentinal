using System;
using UnityEngine.UIElements;

namespace Sentinal.UIToolkit
{
    /// <summary>
    /// Shared click/submit activation subscription helper for <see cref="Button"/> and generic
    /// <see cref="VisualElement"/>s so <see cref="ClickCommandBinding"/>, <see cref="UIToolkitViewLink"/>, and
    /// <see cref="UIToolkitTabbedView"/> handle pointer and gamepad activation identically.
    /// </summary>
    internal sealed class VisualElementActivationHandle
    {
        private readonly VisualElement element;
        private readonly Action buttonCallback;
        private readonly EventCallback<ClickEvent> clickCallback;
        private readonly EventCallback<NavigationSubmitEvent> submitCallback;
        private bool disposed;

        private VisualElementActivationHandle(VisualElement target, Action onActivated)
        {
            element = target;
            if (target is Button button)
            {
                buttonCallback = onActivated;
                button.clicked += buttonCallback;
            }
            else
            {
                clickCallback = _ => onActivated();
                submitCallback = _ => onActivated();
                target.RegisterCallback(clickCallback);
                target.RegisterCallback(submitCallback);
            }
        }

        public static VisualElementActivationHandle Subscribe(VisualElement target, Action onActivated) =>
            new(target, onActivated);

        public void Unsubscribe()
        {
            if (disposed || element == null)
                return;

            disposed = true;
            if (element is Button button && buttonCallback != null)
            {
                button.clicked -= buttonCallback;
            }
            else
            {
                if (clickCallback != null)
                    element.UnregisterCallback(clickCallback);
                if (submitCallback != null)
                    element.UnregisterCallback(submitCallback);
            }
        }
    }
}
