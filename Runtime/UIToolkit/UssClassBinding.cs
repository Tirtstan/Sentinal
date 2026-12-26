using System.Collections.Generic;
using Unity.Properties;
using UnityEngine.UIElements;

namespace Sentinal.UIToolkit
{
    /// <summary>
    /// Unity 6.7+ <see cref="CustomBinding"/> that toggles a USS modifier class on the target
    /// <see cref="VisualElement"/> from a <see cref="bool"/> property on the active data source.
    /// When attaching multiple <see cref="UssClassBinding"/> instances to the same element, assign distinct
    /// <c>property</c> ids in UXML (for example <c>property="uss-class:ready-dot--active"</c>).
    /// </summary>
    [UxmlObject]
    public partial class UssClassBinding : CustomBinding, IDataSourceProvider
    {
        private readonly Dictionary<VisualElement, string> appliedClasses = new();

        public object dataSource { get; set; }
        public PropertyPath dataSourcePath { get; set; }

        [UxmlAttribute("data-source-path")]
        public string DataSourcePathString
        {
            get => dataSourcePath.ToString();
            set => dataSourcePath = string.IsNullOrEmpty(value) ? default : new PropertyPath(value);
        }

        [UxmlAttribute("class-name")]
        public string ClassName { get; set; } = string.Empty;

        [UxmlAttribute("invert")]
        public bool Invert { get; set; }

        public UssClassBinding()
        {
            updateTrigger = BindingUpdateTrigger.OnSourceChanged;
        }

        protected override void OnDeactivated(in BindingActivationContext context) =>
            ClearAppliedClass(context.targetElement);

        protected override BindingResult Update(in BindingContext context)
        {
            VisualElement element = context.targetElement;
            if (string.IsNullOrEmpty(ClassName))
            {
                ClearAppliedClass(element);
                return new BindingResult(
                    BindingStatus.Failure,
                    $"{nameof(UssClassBinding)} expected a non-empty class-name attribute on '{element.name}'."
                );
            }

            object source = context.dataSource;
            if (source == null)
            {
                ClearAppliedClass(element);
                return new BindingResult(BindingStatus.Pending);
            }

            if (context.dataSourcePath.IsEmpty)
            {
                ClearAppliedClass(element);
                return new BindingResult(
                    BindingStatus.Failure,
                    $"{nameof(UssClassBinding)} expected a data-source-path on '{element.name}'."
                );
            }

            if (!TryReadBool(ref source, context.dataSourcePath, out bool value))
            {
                ClearAppliedClass(element);
                return new BindingResult(
                    BindingStatus.Failure,
                    $"{nameof(UssClassBinding)} expected a bool property at '{context.dataSourcePath}' on '{source.GetType().Name}'."
                );
            }

            if (appliedClasses.TryGetValue(element, out string previousClass) && previousClass != ClassName)
                element.RemoveFromClassList(previousClass);

            bool enable = Invert ? !value : value;
            element.EnableInClassList(ClassName, enable);

            if (enable)
                appliedClasses[element] = ClassName;
            else
                appliedClasses.Remove(element);

            return new BindingResult(BindingStatus.Success);
        }

        private void ClearAppliedClass(VisualElement element)
        {
            if (element == null)
                return;

            if (appliedClasses.Remove(element, out string applied) && !string.IsNullOrEmpty(applied))
                element.RemoveFromClassList(applied);
        }

        private static bool TryReadBool(ref object source, in PropertyPath path, out bool value)
        {
            if (PropertyContainer.TryGetValue(ref source, path, out value))
                return true;

            if (PropertyContainer.TryGetValue(ref source, path, out object boxed) && boxed is bool flag)
            {
                value = flag;
                return true;
            }

            value = false;
            return false;
        }
    }
}
