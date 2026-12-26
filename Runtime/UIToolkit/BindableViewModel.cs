using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine.UIElements;

namespace Sentinal.UIToolkit
{
    /// <summary>
    /// Base class for Unity 6.7+ UI Toolkit runtime data-binding ViewModels.
    /// Implements both <see cref="INotifyBindablePropertyChanged"/> (per-property updates) and
    /// <see cref="IDataSourceViewHashProvider"/> (version gating) so bindings update only when a property changes
    /// instead of polling every frame.
    /// </summary>
    public abstract class BindableViewModel : INotifyBindablePropertyChanged, IDataSourceViewHashProvider
    {
        private long viewVersion;

        public event EventHandler<BindablePropertyChangedEventArgs> propertyChanged;

        public long GetViewHashCode() => viewVersion;

        /// <summary>
        /// Assigns <paramref name="field"/> when <paramref name="value"/> differs and notifies UI Toolkit bindings.
        /// Returns true when the value changed.
        /// </summary>
        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string propertyName = "")
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
                return false;

            field = value;
            Notify(propertyName);
            return true;
        }

        /// <summary>Notifies UI Toolkit bindings that <paramref name="propertyName"/> changed.</summary>
        protected void Notify([CallerMemberName] string propertyName = "")
        {
            viewVersion++;
            propertyChanged?.Invoke(this, new BindablePropertyChangedEventArgs(propertyName));
        }
    }
}
