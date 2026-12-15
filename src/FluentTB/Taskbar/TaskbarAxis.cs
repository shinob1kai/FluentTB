namespace FluentTB
{
    // Reuse the horizontal layout calculation for vertical taskbars by swapping
    // axes. Coordinates remain physical screen pixels until region creation.
    internal static class TaskbarAxis
    {
        internal static LocalPInvoke.RECT Transpose(LocalPInvoke.RECT rect) => new LocalPInvoke.RECT
        {
            Left = rect.Top, Top = rect.Left, Right = rect.Bottom, Bottom = rect.Right
        };

        internal static Types.Taskbar Horizontal(Types.Taskbar taskbar)
        {
            if (Taskbar.IsHorizontal(taskbar)) return taskbar;
            return new Types.Taskbar
            {
                TaskbarHwnd = taskbar.TaskbarHwnd,
                TaskbarRect = Transpose(taskbar.TaskbarRect),
                AppListRect = Transpose(taskbar.AppListRect),
                TrayRect = Transpose(taskbar.TrayRect),
                WidgetsRect = Transpose(taskbar.WidgetsRect),
                ClockRect = Transpose(taskbar.ClockRect),
                ClockHwnd = taskbar.ClockHwnd,
                ScaleFactor = taskbar.ScaleFactor
            };
        }

        internal static Types.Settings VerticalSettings(Types.Settings settings)
        {
            var result = settings.Clone();
            result.MarginLeft = settings.MarginTop;
            result.MarginRight = settings.MarginBottom;
            result.MarginTop = settings.MarginLeft;
            result.MarginBottom = settings.MarginRight;
            // TaskbarAl describes horizontal alignment. Follow measured vertical
            // button positions even when Windows retains its old alignment value.
            result.IsCentred = true;
            return result;
        }

        internal static LocalPInvoke.RECT WindowRect(int left, int top, int right, int bottom, bool vertical)
        {
            var rect = new LocalPInvoke.RECT { Left = left, Top = top, Right = right, Bottom = bottom };
            return vertical ? Transpose(rect) : rect;
        }
    }
}
