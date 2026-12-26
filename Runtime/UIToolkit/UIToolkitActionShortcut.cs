#if ENABLE_INPUT_SYSTEM
using System.Collections;
using Sentinal.InputSystem;
using Sentinal.InputSystem.Components;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Sentinal.UIToolkit
{
    /// <summary>
    /// Maps a player's <see cref="InputActionSelector"/> to a named UI Toolkit element (sending a
    /// <see cref="NavigationSubmitEvent"/> so <see cref="Button.clicked"/> and custom submit handlers fire)
    /// and/or a <see cref="UnityEvent"/>, while honoring Sentinal focus, <see cref="SentinalView.InputDelay"/>,
    /// fresh-press rejection, and text-field editing guards.
    /// </summary>
    [AddComponentMenu("Sentinal/UI Toolkit/UI Toolkit Action Shortcut")]
    [RequireComponent(typeof(UIToolkitViewHost))]
    public sealed class UIToolkitActionShortcut : ViewInputComponent
    {
        [Header("Action")]
        [SerializeField]
        [Tooltip("Input action that activates this shortcut.")]
        private InputActionSelector action = new("Submit");

        [SerializeField]
        [Tooltip("Do not trigger while the user is typing in an editable UI Toolkit text field.")]
        private bool ignoreWhileEditingText = true;

        [SerializeField]
        [Tooltip("Defer invocation by one frame so other callbacks finish processing this press first.")]
        private bool deferExecution;

        [Header("Target")]
        [SerializeField]
        [Tooltip(
            "Optional Unity 6.7 VisualElementReference to submit when triggered. Takes precedence over Target Element Name."
        )]
        private VisualElementReference targetElement = new();

        [SerializeField]
        [Tooltip("Optional UXML name of a Button or interactive VisualElement inside this host to submit.")]
        private string targetElementName = "";

        [SerializeField]
        [Tooltip("Optional callback invoked whenever the shortcut triggers.")]
        private UnityEvent onTriggered = new();

        private readonly VisualElementReferenceTracker targetRefTracker = new();
        private UIToolkitViewHost host;
        private InputAction boundAction;
        private bool triggerPending;

        public UnityEvent OnTriggered => onTriggered;

        protected override void Subscribe(PlayerInput player)
        {
            if (action == null || !action.IsValid())
                return;

            boundAction = action.FindAction(player);
            if (boundAction != null)
                boundAction.performed += OnPerformed;
        }

        protected override void Unsubscribe()
        {
            if (boundAction != null)
                boundAction.performed -= OnPerformed;
            boundAction = null;
            triggerPending = false;
        }

        private void OnPerformed(InputAction.CallbackContext context)
        {
            if (!CanProcessInput(context))
                return;

            if (ignoreWhileEditingText && host != null && host.IsEditingText())
                return;

            if (deferExecution)
            {
                if (!triggerPending && isActiveAndEnabled)
                {
                    triggerPending = true;
                    StartCoroutine(TriggerNextFrame());
                }

                return;
            }

            TriggerNow();
        }

        private IEnumerator TriggerNextFrame()
        {
            yield return null;
            triggerPending = false;
            if (isActiveAndEnabled)
                TriggerNow();
        }

        protected override void OnEnable()
        {
            targetRefTracker.Bind(targetElement);
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            targetRefTracker.Unbind();
            base.OnDisable();
        }

        private void TriggerNow()
        {
            VisualElement target = ResolveTargetElement();
            if (target != null)
            {
                if (!target.enabledInHierarchy || target.resolvedStyle.display == DisplayStyle.None)
                    return;

                using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
                {
                    submit.target = target;
                    target.SendEvent(submit);
                }
            }

            onTriggered?.Invoke();
        }

        private VisualElement ResolveTargetElement()
        {
            if (VisualElementReferenceTracker.IsAssigned(targetElement))
                return targetRefTracker.Resolved;

            if (!string.IsNullOrEmpty(targetElementName) && host != null && host.RootElement != null)
                return host.RootElement.Q<VisualElement>(targetElementName);

            return null;
        }

        private void Awake() => TryGetComponent(out host);
    }
}
#endif
