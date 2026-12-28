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
    /// Unity 6.7+ <c>[UxmlElement]</c> arcade spinner control (<see cref="BaseField{TValueType}"/> of <see cref="int"/>).
    /// Replaces clunky dropdowns and sliders for crisp keyboard, gamepad, and mouse navigation: supports
    /// <see cref="SpinnerOrientation.Horizontal"/>, <see cref="SpinnerOrientation.Vertical"/>, and
    /// <see cref="SpinnerOrientation.Both"/>, wraps options by default, and supports optional
    /// <see cref="RequireSubmitToEdit"/> implementing <see cref="IEditModeElement"/>.
    /// </summary>
    [UxmlElement]
    public partial class SpinnerElement : BaseField<int>, IEditModeElement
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
        private string prevText = string.Empty;
        private string nextText = string.Empty;
        private bool hasPendingIndex;
        private int pendingIndex;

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

        [CreateProperty]
        [UxmlAttribute("can-edit-value")]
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

        [CreateProperty]
        public bool IsEditing => isEditing;

        [UxmlAttribute("format-string")]
        public string FormatString
        {
            get => formatString;
            set
            {
                formatString = value ?? string.Empty;
                UpdateUI();
            }
        }

        /// <summary>Optional label for the previous arrow button. Empty uses orientation-based default glyph.</summary>
        [UxmlAttribute("prev-text")]
        public string PrevText
        {
            get => prevText;
            set
            {
                prevText = value ?? string.Empty;
                ApplyOrientationVisuals();
            }
        }

        /// <summary>Optional label for the next arrow button. Empty uses orientation-based default glyph.</summary>
        [UxmlAttribute("next-text")]
        public string NextText
        {
            get => nextText;
            set
            {
                nextText = value ?? string.Empty;
                ApplyOrientationVisuals();
            }
        }

        /// <summary>Comma-separated UXML authoring shortcut for initial options (e.g. <c>"OFF,STP,FSR"</c>).</summary>
        [UxmlAttribute("choices")]
        public string Choices
        {
            get => string.Join(",", options);
            set
            {
                options.Clear();
                if (!string.IsNullOrEmpty(value))
                {
                    string[] parts = value.Split(',');
                    for (int i = 0; i < parts.Length; i++)
                        options.Add(parts[i].Trim());
                }

                SetValueWithoutNotify(ClampIndex(rawValue));
            }
        }

        /// <summary>Bindable option labels for Unity 6.7+ <see cref="DataBinding"/> (<c>ToTarget</c>).</summary>
        [CreateProperty]
        public IReadOnlyList<string> OptionsList
        {
            get => options;
            set => ApplyOptions(value, hasPendingIndex ? pendingIndex : rawValue, keepPendingIfEmpty: true, notify: false);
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
            base.SetValueWithoutNotify(ClampIndex(newValue));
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

        public void CancelEdit() => SetEditing(false);

        public void SetOptions(IReadOnlyList<string> newOptions, int initialIndex = 0, bool notify = false) =>
            ApplyOptions(newOptions, initialIndex, keepPendingIfEmpty: false, notify: notify);

        private void ApplyOptions(IReadOnlyList<string> newOptions, int desiredIndex, bool keepPendingIfEmpty, bool notify)
        {
            options.Clear();
            if (newOptions != null)
            {
                for (int i = 0; i < newOptions.Count; i++)
                    options.Add(newOptions[i] ?? string.Empty);
            }

            if (options.Count == 0)
            {
                if (!keepPendingIfEmpty)
                    hasPendingIndex = false;
                UpdateUI();
                return;
            }

            hasPendingIndex = false;
            int clamped = ClampIndex(desiredIndex);
            if (notify)
                value = clamped;
            else
                base.SetValueWithoutNotify(clamped);
            UpdateUI();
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

            value = next;
            ValueStepped?.Invoke(this, delta > 0 ? 1 : -1);
            return true;
        }

        private int ClampIndex(int index) => options.Count == 0 ? 0 : Mathf.Clamp(index, 0, options.Count - 1);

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

            // Single Cancel owner: Sentinal's Back chain calls CancelEdit() when a view owns this screen.
            if (SentinalViewRouter.CurrentView == null)
                CancelEdit();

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
            panel?.focusController?.IgnoreEvent(evt);
            evt.StopPropagation();
        }

        private void ApplyOrientationVisuals()
        {
            bool vertical = orientation == SpinnerOrientation.Vertical;
            EnableInClassList(VerticalUssClassName, vertical);
            prevButton.text = !string.IsNullOrEmpty(prevText) ? prevText : (vertical ? "▲" : "◀");
            nextButton.text = !string.IsNullOrEmpty(nextText) ? nextText : (vertical ? "▼" : "▶");
        }

        private void UpdateUI()
        {
            string raw = CurrentValue;
            valueLabel.text = string.IsNullOrEmpty(formatString) ? raw : FormatSafe(formatString, raw);
            EnableInClassList(UnavailableUssClassName, !canEditValue);

            bool restrictEnds = disableButtonsAtEnds && !wrap && options.Count > 0;
            bool canPrev = canEditValue && (!restrictEnds || rawValue > 0);
            bool canNext = canEditValue && (!restrictEnds || rawValue < options.Count - 1);
            prevButton.SetEnabled(canPrev);
            nextButton.SetEnabled(canNext);
        }

        private static string FormatSafe(string format, string raw)
        {
            try
            {
                return string.Format(format, raw);
            }
            catch (FormatException)
            {
                Debug.LogError($"{nameof(SpinnerElement)} expected a valid format string; actual: '{format}'.");
                return raw;
            }
        }
    }
}
