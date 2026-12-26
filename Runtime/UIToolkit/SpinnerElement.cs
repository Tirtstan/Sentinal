using System;
using System.Collections.Generic;
using Unity.Properties;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sentinal.UIToolkit
{
    /// <summary>Which directional navigation axis steps a <see cref="SpinnerElement"/>.</summary>
    public enum SpinnerOrientation
    {
        /// <summary>Left/Right step the value; Up/Down move focus to sibling rows.</summary>
        Horizontal,

        /// <summary>Up/Down step the value; Left/Right move focus to sibling columns.</summary>
        Vertical,

        /// <summary>Left/Up step backward and Right/Down step forward.</summary>
        Both,
    }

    /// <summary>
    /// Unity 6.7+ <see cref="BaseField{TValueType}"/> (<c>int</c> index) arcade spinner control with native
    /// <c>Unity.Properties</c> two-way data binding (<see cref="BaseField{TValueType}.value"/>) and
    /// <see cref="ChangeEvent{T}"/> support. Preserves pending indices when <c>value</c> binds before
    /// <see cref="OptionsList"/>, never writes back snapped/clamped indices on programmatic apply, and dims in place
    /// via <see cref="CanEditValue"/> while remaining gamepad-focusable.
    /// </summary>
    [UxmlElement]
    public partial class SpinnerElement : BaseField<int>
    {
        public const string UssClassName = "sentinal-spinner";
        public const string LabelUssClassName = "sentinal-spinner__label";
        public const string ControlUssClassName = "sentinal-spinner__control";
        public const string PrevButtonUssClassName = "sentinal-spinner__prev";
        public const string NextButtonUssClassName = "sentinal-spinner__next";
        public const string ArrowUssClassName = "sentinal-spinner__arrow";
        public const string ValueUssClassName = "sentinal-spinner__value";
        public const string VerticalUssClassName = "sentinal-spinner--vertical";
        public const string EditingUssClassName = "sentinal-spinner--editing";
        public const string UnavailableUssClassName = "sentinal-spinner--unavailable";

        private readonly VisualElement controlRow;
        private readonly Button prevButton;
        private readonly Label valueLabel;
        private readonly Button nextButton;
        private readonly List<string> options = new();

        private SpinnerOrientation orientation = SpinnerOrientation.Horizontal;
        private bool wrap = true;
        private bool disableButtonsAtEnds;
        private bool canEditValue = true;
        private bool requireSubmitToEdit;
        private bool isEditing;
        private string formatString = string.Empty;
        private bool hasPendingIndex;
        private int pendingIndex;

        public event Action<int> ValueChanged;
        public event Action<SpinnerElement, int> ValueStepped;
        public event Action<bool> EditingChanged;

        [UxmlAttribute("orientation")]
        public SpinnerOrientation Orientation
        {
            get => orientation;
            set
            {
                if (orientation == value)
                    return;

                orientation = value;
                ApplyOrientationVisuals();
            }
        }

        [UxmlAttribute("wrap")]
        public bool Wrap
        {
            get => wrap;
            set
            {
                if (wrap == value)
                    return;

                wrap = value;
                UpdateUI();
            }
        }

        [UxmlAttribute("disable-buttons-at-ends")]
        public bool DisableButtonsAtEnds
        {
            get => disableButtonsAtEnds;
            set
            {
                if (disableButtonsAtEnds == value)
                    return;

                disableButtonsAtEnds = value;
                UpdateUI();
            }
        }

        /// <summary>
        /// Allows editing while keeping this field focusable on keyboard/gamepad. When false, applies
        /// <see cref="UnavailableUssClassName"/> so rows dim in place without creating navigation dead-ends.
        /// </summary>
        [UxmlAttribute("can-edit-value")]
        [CreateProperty]
        public bool CanEditValue
        {
            get => canEditValue;
            set
            {
                if (canEditValue == value)
                    return;

                canEditValue = value;
                if (!canEditValue)
                    SetEditing(false);
                UpdateUI();
                NotifyPropertyChanged(nameof(CanEditValue));
            }
        }

        /// <summary>
        /// When true, directional navigation moves focus past this spinner until the user presses Submit to enter
        /// edit mode (toggling <see cref="IsEditing"/> and <see cref="EditingUssClassName"/>). Off by default.
        /// </summary>
        [UxmlAttribute("require-submit-to-edit")]
        public bool RequireSubmitToEdit
        {
            get => requireSubmitToEdit;
            set
            {
                if (requireSubmitToEdit == value)
                    return;

                requireSubmitToEdit = value;
                if (!requireSubmitToEdit)
                    SetEditing(false);
            }
        }

        /// <summary>True while <see cref="RequireSubmitToEdit"/> is enabled and the user has engaged edit mode.</summary>
        [CreateProperty]
        public bool IsEditing => isEditing;

        [UxmlAttribute("format-string")]
        [CreateProperty]
        public string FormatString
        {
            get => formatString;
            set
            {
                string next = value ?? string.Empty;
                if (formatString == next)
                    return;

                formatString = next;
                UpdateUI();
                NotifyPropertyChanged(nameof(FormatString));
            }
        }

        /// <summary>Comma-separated UXML authoring shortcut for discrete options (e.g. <c>"OFF,STP,FSR"</c>).</summary>
        [UxmlAttribute("choices")]
        public string Choices
        {
            get => string.Join(",", options);
            set
            {
                var parsed = new List<string>();
                if (!string.IsNullOrEmpty(value))
                {
                    string[] parts = value.Split(',');
                    for (int i = 0; i < parts.Length; i++)
                        parsed.Add(parts[i].Trim());
                }

                ApplyOptions(
                    parsed,
                    hasPendingIndex ? pendingIndex : rawValue,
                    keepPendingIfEmpty: true,
                    notify: false
                );
            }
        }

        /// <summary>
        /// Bindable option list for ViewModel-supplied static or dynamic choices (<see cref="OptionList{T}.Labels"/>).
        /// Preserves any index applied before options arrived so binding order does not matter.
        /// </summary>
        [CreateProperty]
        public IReadOnlyList<string> OptionsList
        {
            get => options;
            set =>
                ApplyOptions(value, hasPendingIndex ? pendingIndex : rawValue, keepPendingIfEmpty: true, notify: false);
        }

        /// <summary>Alias for <see cref="BaseField{TValueType}.value"/>.</summary>
        public int Index
        {
            get => value;
            set => SetIndex(value, notify: false);
        }

        public int OptionCount => options.Count;

        public string CurrentValue =>
            options.Count > 0 && rawValue >= 0 && rawValue < options.Count ? options[rawValue] : string.Empty;

        public SpinnerElement()
            : this(null) { }

        public SpinnerElement(string label)
            : base(label, CreateControlContainer(out Button prev, out Label valueLbl, out Button next))
        {
            AddToClassList(UssClassName);
            labelElement.AddToClassList(LabelUssClassName);
            labelElement.pickingMode = PickingMode.Ignore;

            controlRow = this.Q(className: inputUssClassName);
            controlRow.AddToClassList(ControlUssClassName);
            prevButton = prev;
            valueLabel = valueLbl;
            nextButton = next;

            prevButton.clicked += OnPrevClicked;
            nextButton.clicked += OnNextClicked;

            ApplyOrientationVisuals();
            UpdateUI();

            RegisterCallback<NavigationMoveEvent>(OnNavigationMove);
            RegisterCallback<NavigationSubmitEvent>(OnNavigationSubmit);
            RegisterCallback<NavigationCancelEvent>(OnNavigationCancel);
            RegisterCallback<FocusOutEvent>(OnFocusOut);
        }

        private static VisualElement CreateControlContainer(out Button prev, out Label valueLbl, out Button next)
        {
            var container = new VisualElement();

            prev = new Button { focusable = false };
            prev.AddToClassList(ArrowUssClassName);
            prev.AddToClassList(PrevButtonUssClassName);

            valueLbl = new Label { pickingMode = PickingMode.Ignore };
            valueLbl.AddToClassList(ValueUssClassName);

            next = new Button { focusable = false };
            next.AddToClassList(ArrowUssClassName);
            next.AddToClassList(NextButtonUssClassName);

            container.Add(prev);
            container.Add(valueLbl);
            container.Add(next);
            return container;
        }

        public override void SetValueWithoutNotify(int newValue)
        {
            if (options.Count == 0)
            {
                pendingIndex = newValue;
                hasPendingIndex = true;
                base.SetValueWithoutNotify(newValue);
                UpdateUI();
                return;
            }

            hasPendingIndex = false;
            int clamped = Mathf.Clamp(newValue, 0, options.Count - 1);
            base.SetValueWithoutNotify(clamped);
            UpdateUI();
        }

        public void SetEditing(bool editing)
        {
            bool next = editing && requireSubmitToEdit && CanInteract();
            if (isEditing == next)
                return;

            isEditing = next;
            EnableInClassList(EditingUssClassName, isEditing);
            NotifyPropertyChanged(nameof(IsEditing));
            EditingChanged?.Invoke(isEditing);
        }

        public void SetOptions(IReadOnlyList<string> newOptions, int initialIndex = 0, bool notify = false) =>
            ApplyOptions(newOptions, initialIndex, keepPendingIfEmpty: false, notify: notify);

        /// <summary>Populates discrete numeric options (e.g. 0..100 step 5 formatted as <c>"{0}%"</c>).</summary>
        public void SetNumericRange(int min, int max, int step, int initialValue, string format = "{0}")
        {
            OptionList<int> list = OptionList<int>.NumericRange(min, max, step, format);
            int bestIndex = Mathf.Max(0, list.IndexOf(initialValue, allowNearest: true));
            ApplyOptions(list.Labels, bestIndex, keepPendingIfEmpty: false, notify: false);
        }

        public bool Prev() => Step(-1);

        public bool Next() => Step(1);

        public bool Step(int delta)
        {
            if (!CanInteract() || options.Count == 0 || delta == 0)
                return false;

            int next = rawValue + delta;
            if (next < 0)
                next = wrap ? options.Count - 1 : 0;
            else if (next >= options.Count)
                next = wrap ? 0 : options.Count - 1;

            if (next == rawValue)
                return false;

            hasPendingIndex = false;
            value = next;
            ValueChanged?.Invoke(rawValue);
            ValueStepped?.Invoke(this, delta > 0 ? 1 : -1);
            return true;
        }

        public void SetIndex(int index, bool notify = true)
        {
            if (options.Count == 0)
            {
                SetValueWithoutNotify(index);
                return;
            }

            int clamped = Mathf.Clamp(index, 0, options.Count - 1);
            if (clamped == rawValue)
                return;

            if (notify)
            {
                value = clamped;
                ValueChanged?.Invoke(rawValue);
            }
            else
            {
                SetValueWithoutNotify(clamped);
            }
        }

        public void SetValue(string target, bool notify = true)
        {
            int index = options.IndexOf(target);
            if (index >= 0)
                SetIndex(index, notify);
        }

        private void ApplyOptions(
            IReadOnlyList<string> newOptions,
            int desiredIndex,
            bool keepPendingIfEmpty,
            bool notify
        )
        {
            options.Clear();
            if (newOptions != null)
            {
                for (int i = 0; i < newOptions.Count; i++)
                    options.Add(newOptions[i] ?? string.Empty);
            }

            if (options.Count == 0)
            {
                if (keepPendingIfEmpty)
                {
                    pendingIndex = desiredIndex;
                    hasPendingIndex = true;
                }

                UpdateUI();
                NotifyPropertyChanged(nameof(OptionsList));
                return;
            }

            hasPendingIndex = false;
            int clamped = Mathf.Clamp(desiredIndex, 0, options.Count - 1);
            bool changed = clamped != rawValue;

            if (notify && changed)
            {
                value = clamped;
                ValueChanged?.Invoke(rawValue);
            }
            else
            {
                // Apply silently so binding-order resolution or clamping never writes back into the ViewModel.
                base.SetValueWithoutNotify(clamped);
                UpdateUI();
            }

            NotifyPropertyChanged(nameof(OptionsList));
        }

        private bool CanInteract() => enabledInHierarchy && canEditValue;

        private void OnPrevClicked()
        {
            if (!CanInteract())
                return;

            Focus();
            Prev();
        }

        private void OnNextClicked()
        {
            if (!CanInteract())
                return;

            Focus();
            Next();
        }

        private void OnNavigationSubmit(NavigationSubmitEvent evt)
        {
            if (!requireSubmitToEdit || !CanInteract())
                return;

            SetEditing(!isEditing);
            evt.StopPropagation();
        }

        private void OnNavigationCancel(NavigationCancelEvent evt)
        {
            if (!isEditing)
                return;

            SetEditing(false);
            evt.StopPropagation();
        }

        private void OnFocusOut(FocusOutEvent evt)
        {
            if (isEditing)
                SetEditing(false);
        }

        private void OnNavigationMove(NavigationMoveEvent evt)
        {
            if (!CanInteract())
                return;

            if (requireSubmitToEdit && !isEditing)
                return;

            int delta = orientation switch
            {
                SpinnerOrientation.Horizontal => evt.direction switch
                {
                    NavigationMoveEvent.Direction.Left => -1,
                    NavigationMoveEvent.Direction.Right => 1,
                    _ => 0,
                },
                SpinnerOrientation.Vertical => evt.direction switch
                {
                    NavigationMoveEvent.Direction.Up => -1,
                    NavigationMoveEvent.Direction.Down => 1,
                    _ => 0,
                },
                SpinnerOrientation.Both => evt.direction switch
                {
                    NavigationMoveEvent.Direction.Left or NavigationMoveEvent.Direction.Up => -1,
                    NavigationMoveEvent.Direction.Right or NavigationMoveEvent.Direction.Down => 1,
                    _ => 0,
                },
                _ => 0,
            };

            if (delta == 0)
            {
                if (isEditing)
                {
                    panel?.focusController?.IgnoreEvent(evt);
                    evt.StopPropagation();
                }

                return;
            }

            Step(delta);
            // Tell FocusController to ignore this move so focus stays on the spinner even when neighbors sit along the same axis.
            panel?.focusController?.IgnoreEvent(evt);
            evt.StopPropagation();
        }

        private void ApplyOrientationVisuals()
        {
            bool vertical = orientation == SpinnerOrientation.Vertical;
            EnableInClassList(VerticalUssClassName, vertical);
            prevButton.text = vertical ? "▲" : "◀";
            nextButton.text = vertical ? "▼" : "▶";
        }

        private void UpdateUI()
        {
            string raw = CurrentValue;
            valueLabel.text = OptionList<string>.FormatSafe(formatString, raw);

            EnableInClassList(UnavailableUssClassName, !canEditValue);

            bool restrictEnds = disableButtonsAtEnds && !wrap && options.Count > 0;
            bool canPrev = canEditValue && (!restrictEnds || rawValue > 0);
            bool canNext = canEditValue && (!restrictEnds || rawValue < options.Count - 1);
            prevButton.SetEnabled(canPrev);
            nextButton.SetEnabled(canNext);
        }
    }
}
