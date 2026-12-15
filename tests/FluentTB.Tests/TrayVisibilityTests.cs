using System;
using System.Reflection;
using System.Runtime.InteropServices;

namespace FluentTB.Tests
{
    internal static class TrayVisibilityTests
    {
        [DllImport("gdi32.dll")]
        private static extern bool PtInRegion(IntPtr region, int x, int y);

        internal static int Run()
        {
            int checks = 0;
            void Check(bool value, string message) { checks++; if (!value) throw new InvalidOperationException(message); }
            var background = typeof(Background).GetMethod("ResolveTrayVisibility", BindingFlags.Static | BindingFlags.NonPublic);
            var create = typeof(Types).Assembly.GetType("FluentTB.Taskbar")
                .GetMethod("CreateDynamicTaskbarRegion", BindingFlags.Static | BindingFlags.NonPublic);

            foreach (int origin in new[] { -1080, 0, 1920 })
            foreach (bool vertical in new[] { false, true })
            foreach (bool saved in new[] { false, true })
            {
                LocalPInvoke.RECT Rect(int start, int end) => vertical
                    ? new LocalPInvoke.RECT { Left = 0, Right = 48, Top = origin + start, Bottom = origin + end }
                    : new LocalPInvoke.RECT { Left = origin + start, Right = origin + end, Top = 0, Bottom = 48 };
                LocalPInvoke.POINT Point(int along, int across = 24) => vertical
                    ? new LocalPInvoke.POINT { x = across, y = origin + along }
                    : new LocalPInvoke.POINT { x = origin + along, y = across };
                var bar = new Types.Taskbar { ScaleFactor = 1, TaskbarRect = Rect(0, 1080),
                    AppListRect = Rect(100, 400), TrayRect = Rect(900, 1080) };
                var settings = new Types.Settings { ShowTray = saved, ShowTrayOnHover = true, MarginBasic = 3 };
                bool Visible(LocalPInvoke.POINT point) => (bool)background.Invoke(null, new object[] { settings, bar, point });
                Check(Visible(Point(950)), "Hover reveals the correct monitor's tray");
                Check(!Visible(Point(500)), "Moving away hides only the hover region");
                Check(!Visible(Point(1080)), "Tray bounds exclude the far edge");
                Check(settings.ShowTray == saved, "Hover never changes the saved preference");
                foreach (bool hovered in new[] { false, true })
                {
                    var effective = settings.Clone();
                    effective.ShowTray = Visible(Point(hovered ? 950 : 500));
                    object[] hoverArgs = { bar, effective, null };
                    IntPtr hoverRegion = (IntPtr)create.Invoke(null, hoverArgs);
                    try
                    {
                        Check(hoverRegion != IntPtr.Zero, "Hover uses a dynamic region");
                        Check((vertical ? PtInRegion(hoverRegion, 24, 950) : PtInRegion(hoverRegion, 950, 24)) == hovered,
                            "Only the hovered tray is included in the GDI region");
                        Check(settings.ShowTray == saved, "Drawing a hover region keeps the saved preference");
                    }
                    finally { if (hoverRegion != IntPtr.Zero) LocalPInvoke.DeleteObject(hoverRegion); }
                }
                settings.ShowTrayOnHover = false;
                Check(Visible(Point(950)) == saved && Visible(Point(500)) == saved,
                    "Disabling hover restores the saved tray preference");
                settings.ShowTrayOnHover = true;
                bar.TrayRect = default;
                Check(Visible(Point(950)) == saved, "Missing geometry keeps the saved preference");

                settings.ShowTrayOnHover = false;
                settings.ShowTray = true;
                object[] args = { bar, settings, null };
                IntPtr region = (IntPtr)create.Invoke(null, args);
                Check(region == IntPtr.Zero, "A requested tray with missing geometry requires the visible full-bar fallback");
                if (region != IntPtr.Zero) LocalPInvoke.DeleteObject(region);

                settings.ShowTray = false;
                args = new object[] { bar, settings, null };
                region = (IntPtr)create.Invoke(null, args);
                try
                {
                    Check(region != IntPtr.Zero, "An intentionally hidden tray still permits dynamic mode");
                    Check(vertical ? PtInRegion(region, 24, 200) : PtInRegion(region, 200, 24),
                        "App buttons remain visible with a hidden tray");
                }
                finally { if (region != IntPtr.Zero) LocalPInvoke.DeleteObject(region); }
            }
            return checks;
        }
    }
}
