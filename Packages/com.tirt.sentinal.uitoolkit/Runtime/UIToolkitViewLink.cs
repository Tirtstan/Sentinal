using UnityEngine;
using UnityEngine.UIElements;

namespace Sentinal.UIToolkit
{
    /// <summary>
    /// Binds a named UI Toolkit element inside a <see cref="UIToolkitSentinalView"/> so clicking or submitting it opens a
    /// <see cref="ViewAddress"/> through <see cref="SentinalViewRouter"/>.
    /// </summary>
    [AddComponentMenu("Sentinal/UI Toolkit/UI Toolkit View Link")]
    [RequireComponent(typeof(UIToolkitSentinalView))]
    public sealed class UIToolkitViewLink : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField]
        [Tooltip(
            "Optional Unity 6.7 VisualElementReference that opens the target view. Takes precedence over Element Name."
        )]
        private VisualElementReference targetElement = new();

        [SerializeField]
        [Tooltip("UXML name of the Button or interactive VisualElement that opens the target view.")]
        private string elementName = "";

        [SerializeField]
        [Tooltip("ViewAddress to resolve and open when activated.")]
        private ViewAddress targetAddress;

        private readonly VisualElementReferenceTracker targetRefTracker = new();
        private UIToolkitSentinalView view;
        private VisualElementActivationHandle boundActivation;

        private void Awake() => TryGetComponent(out view);

        private void OnEnable()
        {
            targetRefTracker.Bind(targetElement, _ => BindElement());
            if (view != null)
            {
                view.Opened += BindElement;
                view.RootReloaded += HandleRootReloaded;
            }
            BindElement();
        }

        private void OnDisable()
        {
            targetRefTracker.Unbind();
            if (view != null)
            {
                view.Opened -= BindElement;
                view.RootReloaded -= HandleRootReloaded;
            }
            UnbindElement();
        }

        private void HandleRootReloaded(VisualElement _) => BindElement();

        private void BindElement()
        {
            UnbindElement();
            VisualElement boundElement = null;
            if (VisualElementReferenceTracker.IsAssigned(targetElement))
                boundElement = targetRefTracker.Resolved;
            else if (!string.IsNullOrEmpty(elementName) && view != null && view.RootElement != null)
                boundElement = view.RootElement.Q<VisualElement>(elementName);

            if (boundElement == null)
                return;

            boundActivation = VisualElementActivationHandle.Subscribe(boundElement, OpenTarget);
        }

        private void UnbindElement()
        {
            boundActivation?.Unsubscribe();
            boundActivation = null;
        }

        private void OpenTarget()
        {
            if (targetAddress == null)
            {
                Debug.LogError($"{name} is missing {nameof(targetAddress)} on {nameof(UIToolkitViewLink)}.", this);
                return;
            }

            SentinalViewRouter.OpenView(targetAddress);
        }
    }
}
