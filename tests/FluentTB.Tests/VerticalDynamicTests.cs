using System;
using System.Reflection;
using System.Runtime.InteropServices;

namespace FluentTB.Tests
{
    internal static class VerticalDynamicTests
    {
        [DllImport("gdi32.dll")]
        private static extern bool PtInRegion(IntPtr region, int x, int y);

        internal static int Run()
        {
            int checks = 0;
            void Check(bool value, string message)
            {
                checks++;
                if (!value) throw new InvalidOperationException(message);
            }
            var type = typeof(Types).Assembly.GetType("FluentTB.Taskbar");
            var canUse = type.GetMethod("CanUseDynamicTaskbar");
            var create = type.GetMethod("CreateDynamicTaskbarRegion", BindingFlags.NonPublic | BindingFlags.Static);
            foreach (bool vertical in new[] { false, true })
            foreach (int edge in new[] { 0, 1872 })
            foreach (int origin in new[] { -2560, 0, 1920 })
            foreach (double scale in new[] { 1.0, 1.5, 2.0 })
            foreach (bool centred in new[] { false, true })
            foreach (bool tray in new[] { false, true })
            foreach (bool widgets in new[] { false, true })
            {
                // Literal physical coordinates: separate from the production axis helper.
                LocalPInvoke.RECT Rect(int start, int end) => vertical
                    ? new LocalPInvoke.RECT { Left = edge, Right = edge + (int)(48 * scale), Top = origin + (int)(start * scale), Bottom = origin + (int)(end * scale) }
                    : new LocalPInvoke.RECT { Left = origin + (int)(start * scale), Right = origin + (int)(end * scale), Top = edge, Bottom = edge + (int)(48 * scale) };
                var bar = new Types.Taskbar
                {
                    ScaleFactor = scale, TaskbarRect = Rect(0, 1080), AppListRect = Rect(0, 400),
                    WidgetsRect = Rect(800, 848), TrayRect = Rect(900, 1080),
                    ClockHwnd = (IntPtr)1, ClockRect = Rect(1030, 1080)
                };
                var settings = new Types.Settings { MarginBasic = 3, CornerRadius = 7,
                    IsCentred = centred, ShowTray = tray, ShowWidgets = widgets };
                string context = $"vertical={vertical}, edge={edge}, origin={origin}, dpi={scale}, centre={centred}";
                Check((bool)canUse.Invoke(null, new object[] { bar }), "Dynamic routing: " + context);
                object[] args = { bar, settings, null };
                IntPtr region = (IntPtr)create.Invoke(null, args);
                try
                {
                    bool Contains(int along, int across = 24) => vertical
                        ? PtInRegion(region, (int)(across * scale), (int)(along * scale))
                        : PtInRegion(region, (int)(along * scale), (int)(across * scale));
                    Check(region != IntPtr.Zero, "Nonempty dynamic region: " + context);
                    Check(Contains(24) && Contains(380), "First and last app retained: " + context);
                    Check(!Contains(500) && !Contains(700), "Long empty middle removed: " + context);
                    Check(Contains(824) == widgets, "Widget visibility: " + context);
                    Check(Contains(950) == tray, "Tray visibility: " + context);
                    Check(!Contains(200, 0), "Cross-axis margin: " + context);
                    var effective = (Types.EffectiveRegion)args[2];
                    Check(vertical ? effective.Height > effective.Width : effective.Width > effective.Height,
                        "Shadow uses physical orientation: " + context);
                    Check(bar.TaskbarRect.Left == Rect(0, 1080).Left && settings.IsCentred == centred,
                        "Layout does not mutate input: " + context);
                }
                finally { if (region != IntPtr.Zero) LocalPInvoke.DeleteObject(region); }

                // The clock can remain visible independently of the tray.
                settings.ShowTray = false;
                settings.ShowClock = true;
                args = new object[] { bar, settings, null };
                region = (IntPtr)create.Invoke(null, args);
                try
                {
                    Check(vertical ? PtInRegion(region, (int)(24 * scale), (int)(1050 * scale))
                        : PtInRegion(region, (int)(1050 * scale), (int)(24 * scale)), "Independent clock: " + context);
                }
                finally { if (region != IntPtr.Zero) LocalPInvoke.DeleteObject(region); }
            }

            // Unequal physical margins must not swap left/right with top/bottom.
            var side = new Types.Taskbar { ScaleFactor = 1.5,
                TaskbarRect = new LocalPInvoke.RECT { Left = -1920, Top = -200, Right = -1848, Bottom = 1420 },
                AppListRect = new LocalPInvoke.RECT { Left = -1920, Top = -50, Right = -1848, Bottom = 400 } };
            var margins = new Types.Settings { MarginBasic = -384, MarginLeft = 4, MarginRight = 8,
                MarginTop = 2, MarginBottom = 6, CornerRadius = 7, IsCentred = false };
            object[] independent = { side, margins, null };
            IntPtr independentRegion = (IntPtr)create.Invoke(null, independent);
            try
            {
                var actual = (Types.EffectiveRegion)independent[2];
                Check(actual.Left == 6 && actual.Width == 54 && actual.Top == 147 && actual.Height == 462,
                    "Vertical physical margins and measured group offset");
                Check(!PtInRegion(independentRegion, 36, 30), "No invented padding before a displaced vertical group");
            }
            finally { if (independentRegion != IntPtr.Zero) LocalPInvoke.DeleteObject(independentRegion); }

            side.AppListRect = default;
            Check(!(bool)canUse.Invoke(null, new object[] { side }), "Empty Explorer snapshot falls back safely");
            side.AppListRect = new LocalPInvoke.RECT { Left = -1900, Top = -250, Right = -1850, Bottom = 400 };
            Check(!(bool)canUse.Invoke(null, new object[] { side }), "Out-of-bounds vertical snapshot rejected");
            side.ScaleFactor = double.NaN;
            Check(!(bool)canUse.Invoke(null, new object[] { side }), "Invalid DPI rejected");
            return checks;
        }
    }
}
