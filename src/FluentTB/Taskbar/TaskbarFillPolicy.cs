namespace FluentTB
{
    internal static class TaskbarFillPolicy
    {
        // Do not infer Task View from a shared XAML class alone. These are shell
        // window identifiers, not UI translations. Unknown hosts fail closed.
        internal static bool IsTaskSwitcher(string windowClass, string title) =>
            windowClass == "MultitaskingViewFrame" || windowClass == "TaskSwitcherWnd" ||
            windowClass == "TaskSwitcherOverlayWnd" ||
            (windowClass == "XamlExplorerHostIslandWindow" &&
                (title == "Task Switching" || title == "Task View"));

        internal static bool IsShellSurface(string windowClass) =>
            windowClass == "Progman" || windowClass == "WorkerW" ||
            windowClass == "Shell_TrayWnd" || windowClass == "Shell_SecondaryTrayWnd" ||
            windowClass == "Button" || windowClass == "ApplicationFrameWindow" ||
            windowClass == "Windows.UI.Core.CoreWindow" || windowClass == "ForegroundStaging" ||
            windowClass == "XamlExplorerHostIslandWindow" ||
            windowClass == "TopLevelWindowForOverflowXamlIsland" ||
            windowClass == "ControlCenterWindow" ||
            windowClass == "MultitaskingViewFrame" || windowClass == "TaskSwitcherWnd" ||
            windowClass == "TaskSwitcherOverlayWnd";
    }
}
