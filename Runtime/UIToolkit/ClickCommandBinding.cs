using System;
using System.Collections.Generic;
using Unity.Properties;
using UnityEngine.UIElements;

namespace Sentinal.UIToolkit
{
    /// <summary>
    /// Unity 6.7+ <see cref="CustomBinding"/> that wires a <see cref="Button"/> click (or click /
    /// <see cref="NavigationSubmitEvent"/> on any interactive <see cref="VisualElement"/>) to an
    /// <see cref="Action"/> property on the active data source directly in UXML. Pair with a <c>ToTarget</c>
    /// <see cref="DataBinding"/> on <c>enabledSelf</c> when a command has a can-execute condition.
    /// </summary>
    [UxmlObject]
    public partial class ClickCommandBinding : CustomBinding, IDataSourceProvider
    {
        private sealed class BoundTarget
        {
            public Action Command;
            public VisualElementActivationHandle Handle;

            public void Invoke() => Command?.Invoke();
        }

        private readonly Dictionary<VisualElement, BoundTarget> targets = new();

        public object dataSource { get; set; }
        public PropertyPath dataSourcePath { get; set; }

        [UxmlAttribute("data-source-path")]
        public string DataSourcePathString
        {
            get => dataSourcePath.ToString();
            set => dataSourcePath = string.IsNullOrEmpty(value) ? default : new PropertyPath(value);
        }

        public ClickCommandBinding()
        {
            updateTrigger = BindingUpdateTrigger.OnSourceChanged;
        }

        protected override void OnActivated(in BindingActivationContext context)
        {
            VisualElement element = context.targetElement;
            if (element == null || targets.ContainsKey(element))
                return;

            var entry = new BoundTarget();
            entry.Handle = VisualElementActivationHandle.Subscribe(element, entry.Invoke);
            targets.Add(element, entry);
        }

        protected override void OnDeactivated(in BindingActivationContext context)
        {
            VisualElement element = context.targetElement;
            if (element == null || !targets.Remove(element, out BoundTarget entry))
                return;

            entry.Command = null;
            entry.Handle?.Unsubscribe();
        }

        protected override BindingResult Update(in BindingContext context)
        {
            VisualElement element = context.targetElement;
            if (element == null || !targets.TryGetValue(element, out BoundTarget entry))
                return new BindingResult(BindingStatus.Pending);

            object source = context.dataSource;
            if (source == null)
            {
                entry.Command = null;
                return new BindingResult(BindingStatus.Pending);
            }

            if (context.dataSourcePath.IsEmpty)
            {
                entry.Command = null;
                return new BindingResult(
                    BindingStatus.Failure,
                    $"{nameof(ClickCommandBinding)} expected a data-source-path on '{element.name}'."
                );
            }

            if (!TryReadAction(ref source, context.dataSourcePath, out Action command))
            {
                entry.Command = null;
                return new BindingResult(
                    BindingStatus.Failure,
                    $"{nameof(ClickCommandBinding)} expected an Action property at '{context.dataSourcePath}' on '{source.GetType().Name}'."
                );
            }

            entry.Command = command;
            return new BindingResult(BindingStatus.Success);
        }

        private static bool TryReadAction(ref object source, in PropertyPath path, out Action command)
        {
            if (PropertyContainer.TryGetValue(ref source, path, out command))
                return true;

            if (PropertyContainer.TryGetValue(ref source, path, out object boxed))
            {
                if (boxed == null)
                {
                    command = null;
                    return true;
                }

                if (boxed is Action action)
                {
                    command = action;
                    return true;
                }
            }

            command = null;
            return false;
        }
    }
}
