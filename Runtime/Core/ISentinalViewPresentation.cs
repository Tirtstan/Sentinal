namespace Sentinal
{
    /// <summary>
    /// Optional UI-framework presentation adapter placed beside a <see cref="SentinalView"/> (for example,
    /// <c>UIToolkitViewHost</c> for Unity 6.7+ UI Toolkit). When absent, <see cref="SentinalView"/> uses its
    /// built-in GameObject activation and uGUI <c>EventSystem</c> selection.
    /// </summary>
    public interface ISentinalViewPresentation
    {
        /// <summary>True when the backing presentation surface is active and attached.</summary>
        bool IsPresentationActive { get; }

        /// <summary>True when this view currently owns active focus/selection on an interactive control inside it.</summary>
        bool HasFocusedElement { get; }

        /// <summary>Shows or hides the presentation surface without requiring the GameObject to be disabled.</summary>
        void SetVisible(bool visible);

        /// <summary>Applies initial or remembered focus to this view's controls.</summary>
        void ApplyFocus(bool rememberLast, bool selectNothing);

        /// <summary>Records the currently focused control within this view before focus moves away.</summary>
        void SaveFocus();

        /// <summary>True while the user is actively typing in a text field inside this view.</summary>
        bool IsEditingText();

        /// <summary>True while an interactive control (TextField or Submit-gated Spinner) is actively in edit mode.</summary>
        bool HasActiveEdit => IsEditingText();

        /// <summary>
        /// Cancels an active control edit (e.g. TextField or Spinner edit mode) and returns true if Back was consumed
        /// instead of closing the view.
        /// </summary>
        bool TryCancelEditing() => false;

        /// <summary>Applies the owning layer's stacking order when the presentation supports explicit sort order.</summary>
        void SetSortOrder(int layerOrder);
    }
}
