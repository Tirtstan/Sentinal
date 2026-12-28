namespace Sentinal
{
    /// <summary>
    /// UI-framework presentation adapter placed beside a <see cref="SentinalView"/> (for example
    /// <c>UIToolkitViewHost</c> or <c>UGuiViewHost</c>). Decouples <see cref="SentinalView"/> lifecycle, layers,
    /// Back chains, and input ownership from any specific Unity UI framework.
    /// </summary>
    public interface ISentinalViewPresentation
    {
        /// <summary>True when the backing presentation surface is active and ready to display.</summary>
        bool IsPresentationActive { get; }

        /// <summary>True when this view currently owns active focus/selection on an interactive control inside it.</summary>
        bool HasFocusedElement { get; }

        /// <summary>
        /// True when visibility is represented by the view GameObject's own active state (so an authored-active
        /// scene view auto-opens on enable). False when the GameObject stays active while closed (e.g. DisplayStyle).
        /// </summary>
        bool UsesGameObjectActivation => false;

        /// <summary>Shows or hides the presentation surface.</summary>
        void SetVisible(bool visible);

        /// <summary>Applies initial or remembered focus to this view's controls.</summary>
        void ApplyFocus(bool rememberLast, bool selectNothing);

        /// <summary>Records the currently focused control within this view before focus moves away.</summary>
        void SaveFocus();

        /// <summary>True while the user is actively entering text inside this view.</summary>
        bool IsEditingText();

        /// <summary>True while an interactive control inside this view is in an active edit mode.</summary>
        bool HasActiveEdit => IsEditingText();

        /// <summary>
        /// Cancels an active control edit and returns true if Back was consumed instead of closing the view.
        /// </summary>
        bool TryCancelEditing() => false;

        /// <summary>Applies the owning layer's stacking order when the presentation supports explicit sort order.</summary>
        void SetSortOrder(int layerOrder);
    }
}
