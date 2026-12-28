namespace Sentinal.UIToolkit
{
    /// <summary>
    /// Implemented by interactive UI Toolkit controls that enter a modal edit state (such as
    /// <see cref="EditGatedTextField"/> and <see cref="SpinnerElement"/> with <c>RequireSubmitToEdit</c>)
    /// so <see cref="UIToolkitViewHost"/> and Sentinal's Back chain can query and cancel active edits without
    /// knowing concrete control types.
    /// </summary>
    public interface IEditModeElement
    {
        /// <summary>True while this control is actively capturing input in edit mode.</summary>
        bool IsEditing { get; }

        /// <summary>Exits edit mode (reverting unconfirmed changes if applicable).</summary>
        void CancelEdit();
    }
}
