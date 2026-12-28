using System.Collections.Generic;

namespace Sentinal
{
    /// <summary>
    /// Implemented by backend tabbed-view controllers (<c>TabbedView</c> in uGUI, <c>UIToolkitTabbedView</c> in
    /// UI Toolkit) so Sentinal inspectors and Sentinal Monitor display tab strips uniformly across UI backends.
    /// </summary>
    public interface ISentinalTabContainer
    {
        SentinalView Owner { get; }
        int CurrentTabIndex { get; }
        int DefaultTabIndex { get; }
        IReadOnlyList<SentinalView> TabPanels { get; }
    }
}
