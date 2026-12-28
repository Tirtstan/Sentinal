using System;
using Unity.Properties;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sentinal.UIToolkit
{
    /// <summary>
    /// Logic-only Unity 6.7+ <see cref="TextField"/> that gates text entry behind Submit (or pointer click) so
    /// keyboard and gamepad directional navigation moves cleanly past text fields. All visual styling stays in USS
    /// via <see cref="EditingUssClassName"/>.
    /// <para>
    /// Lifecycle when <see cref="RequireSubmitToEdit"/> is enabled (default):
    /// focused-only clears text highlight and lets Up/Down navigate away; Submit or click enters edit mode with full
    /// text selection; Enter/Submit confirms and exits edit mode; <see cref="CancelEdit"/> (invoked by Sentinal's
    /// Back chain via <see cref="IEditModeElement"/>) reverts to the pre-edit value and exits edit mode.
    /// </para>
    /// </summary>
    [UxmlElement]
    public partial class EditGatedTextField : TextField, IEditModeElement
    {
        public const string UssClassName = "sentinal-textfield";
        public const string EditingUssClassName = "sentinal-textfield--editing";

        private bool requireSubmitToEdit = true;
        private bool isEditing;
        private string originalValue = string.Empty;
        private bool handlingKeyConfirm;

        public event Action<bool> EditingChanged;

        [UxmlAttribute("require-submit-to-edit")]
        public bool RequireSubmitToEdit
        {
            get => requireSubmitToEdit;
            set
            {
                if (requireSubmitToEdit == value)
                    return;

                requireSubmitToEdit = value;
                if (isEditing && !requireSubmitToEdit)
                    EndEdit(commit: true);
                SyncReadOnlyState();
            }
        }

        [CreateProperty]
        public bool IsEditing => isEditing;

        public EditGatedTextField()
        {
            AddToClassList(UssClassName);
            selectAllOnFocus = false;
            isReadOnly = requireSubmitToEdit;

            RegisterCallback<AttachToPanelEvent>(OnAttachToPanel);
            RegisterCallback<DetachFromPanelEvent>(OnDetachFromPanel);
            RegisterCallback<FocusInEvent>(OnFocusIn, TrickleDown.TrickleDown);
            RegisterCallback<FocusOutEvent>(OnFocusOut);
            RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            RegisterCallback<NavigationSubmitEvent>(OnNavigationSubmit, TrickleDown.TrickleDown);
            RegisterCallback<NavigationCancelEvent>(OnNavigationCancel, TrickleDown.TrickleDown);
            RegisterCallback<NavigationMoveEvent>(OnNavigationMove, TrickleDown.TrickleDown);
        }

        /// <summary>Enters edit mode, storing the current value for revert and keeping full text selection.</summary>
        public bool BeginEdit()
        {
            if (isEditing || !enabledInHierarchy)
                return false;

            originalValue = value ?? string.Empty;
            isEditing = true;
            isReadOnly = false;
            selectAllOnFocus = true;
            AddToClassList(EditingUssClassName);

            VisualElement inputTarget = this.Q(textInputUssName);
            (inputTarget ?? this).Focus();
            SelectAll();
            schedule.Execute(() =>
            {
                if (isEditing)
                    SelectAll();
            });

            EditingChanged?.Invoke(true);
            return true;
        }

        /// <summary>Confirms the current value and exits edit mode.</summary>
        public void ConfirmEdit() => EndEdit(commit: true);

        /// <summary>Reverts to the pre-edit value and exits edit mode.</summary>
        public void CancelEdit() => EndEdit(commit: false);

        private void EndEdit(bool commit)
        {
            if (!isEditing)
                return;

            isEditing = false;
            if (!commit)
                SetValueWithoutNotify(originalValue);

            RemoveFromClassList(EditingUssClassName);
            selectAllOnFocus = false;
            SelectNone();
            SyncReadOnlyState();

            if (panel != null && enabledInHierarchy)
                Focus();

            EditingChanged?.Invoke(false);
        }

        private void OnAttachToPanel(AttachToPanelEvent evt) => SyncReadOnlyState();

        private void OnDetachFromPanel(DetachFromPanelEvent evt)
        {
            if (isEditing)
                EndEdit(commit: true);
        }

        private void SyncReadOnlyState()
        {
            if (isEditing)
            {
                isReadOnly = false;
                return;
            }

            isReadOnly = requireSubmitToEdit;
            if (requireSubmitToEdit)
                selectAllOnFocus = false;
        }

        private void OnFocusIn(FocusInEvent evt)
        {
            if (!requireSubmitToEdit || isEditing)
                return;

            SyncReadOnlyState();
            SelectNone();
            schedule.Execute(() =>
            {
                if (!isEditing)
                {
                    SyncReadOnlyState();
                    SelectNone();
                }
            });
        }

        private void OnFocusOut(FocusOutEvent evt)
        {
            if (!isEditing)
                return;

            // Ignore focus shifts between the TextField wrapper and its inner TextInput child.
            if (evt.relatedTarget is VisualElement related && Contains(related))
                return;

            EndEdit(commit: true);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (!requireSubmitToEdit || isEditing || evt.button != 0)
                return;

            BeginEdit();
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            if (!requireSubmitToEdit)
                return;

            bool isConfirmKey = evt.keyCode is KeyCode.Return or KeyCode.KeypadEnter;
            if (isEditing && !multiline && isConfirmKey)
            {
                handlingKeyConfirm = true;
                ConfirmEdit();
                evt.StopImmediatePropagation();
                schedule.Execute(() => handlingKeyConfirm = false);
            }
        }

        private void OnNavigationSubmit(NavigationSubmitEvent evt)
        {
            if (!requireSubmitToEdit)
                return;

            if (handlingKeyConfirm)
            {
                evt.StopImmediatePropagation();
                return;
            }

            if (isEditing)
            {
                if (!multiline)
                {
                    ConfirmEdit();
                    evt.StopImmediatePropagation();
                }

                return;
            }

            if (BeginEdit())
                evt.StopImmediatePropagation();
        }

        private void OnNavigationCancel(NavigationCancelEvent evt)
        {
            if (!isEditing)
                return;

            // Single Cancel owner: when a SentinalView owns this screen, Sentinal's Back chain calls CancelEdit().
            // Stopping propagation prevents UI Toolkit from blurring the field before Back runs.
            // Outside Sentinal (standalone control), cancel directly.
            if (SentinalViewRouter.CurrentView == null)
                CancelEdit();

            evt.StopImmediatePropagation();
        }

        private void OnNavigationMove(NavigationMoveEvent evt)
        {
            if (!requireSubmitToEdit)
                return;

            if (isEditing)
            {
                // Keep focus locked inside the text field while typing (even if WASD is bound to UI/Navigate).
                panel?.focusController?.IgnoreEvent(evt);
                evt.StopPropagation();
                return;
            }

            // When focused-only on a single-line field, let Up/Down move focus instead of being eaten by TextInput.
            if (
                !multiline
                && evt.direction is NavigationMoveEvent.Direction.Up or NavigationMoveEvent.Direction.Down
                && evt.target is VisualElement target
                && target != this
            )
            {
                evt.StopImmediatePropagation();
                using NavigationMoveEvent forwarded = NavigationMoveEvent.GetPooled(evt.direction, evt.modifiers);
                forwarded.target = this;
                SendEvent(forwarded);
            }
        }
    }
}
