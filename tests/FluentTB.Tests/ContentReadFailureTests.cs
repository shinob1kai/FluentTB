using System;
using System.Reflection;

namespace FluentTB.Tests
{
    internal static class ContentReadFailureTests
    {
        internal static int Run()
        {
            int checks = 0;
            void Check(bool value, string message)
            {
                checks++;
                if (!value) throw new InvalidOperationException(message);
            }

            var taskbarType = typeof(Types).Assembly.GetType("FluentTB.Taskbar");
            var preserve = taskbarType.GetMethod("PreserveContentOnReadFailure", BindingFlags.Static | BindingFlags.NonPublic);
            var refresh = taskbarType.GetMethod("TaskbarRefreshRequired");
            var failed = typeof(Types.Taskbar).GetProperty("ContentReadFailed", BindingFlags.Instance | BindingFlags.NonPublic);
            void MarkFailed(Types.Taskbar bar) => failed.SetValue(bar, true);
            void Preserve(Types.Taskbar oldBar, Types.Taskbar newBar) => preserve.Invoke(null, new object[] { oldBar, newBar });
            bool Refresh(Types.Taskbar oldBar, Types.Taskbar newBar) =>
                (bool)refresh.Invoke(null, new object[] { oldBar, newBar, true });

            foreach (bool vertical in new[] { false, true })
            foreach (int origin in new[] { -2560, 0, 1920 })
            foreach (double scale in new[] { 1.0, 1.5, 2.0 })
            {
                LocalPInvoke.RECT Rect(int start, int end) => vertical
                    ? new LocalPInvoke.RECT { Left = 0, Right = (int)(48 * scale), Top = origin + (int)(start * scale), Bottom = origin + (int)(end * scale) }
                    : new LocalPInvoke.RECT { Left = origin + (int)(start * scale), Right = origin + (int)(end * scale), Top = 0, Bottom = (int)(48 * scale) };
                Types.Taskbar Snapshot() => new Types.Taskbar
                {
                    TaskbarHwnd = (IntPtr)1, AppListHwnd = (IntPtr)2, TrayHwnd = (IntPtr)3,
                    ScaleFactor = scale, TaskbarRect = Rect(0, 1080)
                };
                var previous = Snapshot();
                previous.AppListRect = Rect(100, 400);
                previous.TrayRect = Rect(900, 1080);
                previous.WidgetsRect = Rect(800, 850);
                var timedOut = Snapshot();
                MarkFailed(timedOut);
                Check(Refresh(previous, timedOut), "A failed read reproduces the spurious geometry change");
                Preserve(previous, timedOut);
                Check(!Refresh(previous, timedOut), "Failed read retains the last valid layout");
                Check(timedOut.TrayRect.Left == previous.TrayRect.Left && timedOut.TrayRect.Top == previous.TrayRect.Top &&
                      timedOut.WidgetsRect.Right == previous.WidgetsRect.Right && timedOut.WidgetsRect.Bottom == previous.WidgetsRect.Bottom,
                    "Tray and widget geometry remain consistent with app geometry");
                var recovered = Snapshot();
                recovered.AppListRect = Rect(120, 450);
                Preserve(previous, recovered);
                Check(Refresh(previous, recovered), "The next successful layout change is observed");
                Check(recovered.TrayRect.Right == 0 && recovered.WidgetsRect.Right == 0 &&
                      recovered.TrayRect.Bottom == 0 && recovered.WidgetsRect.Bottom == 0,
                    "Successful reads can remove tray and widget geometry");

                var resized = Snapshot();
                resized.TaskbarRect = Rect(0, 1000);
                MarkFailed(resized);
                Preserve(previous, resized);
                Check(resized.AppListRect.Right == 0 && resized.AppListRect.Bottom == 0,
                    "Changed taskbar bounds do not reuse stale geometry");

                var movedDpi = Snapshot();
                movedDpi.ScaleFactor += 0.25;
                MarkFailed(movedDpi);
                Preserve(previous, movedDpi);
                Check(movedDpi.AppListRect.Right == 0 && movedDpi.AppListRect.Bottom == 0,
                    "Changed DPI does not reuse stale geometry");

                var otherWindow = Snapshot();
                otherWindow.TaskbarHwnd = (IntPtr)4;
                MarkFailed(otherWindow);
                Preserve(previous, otherWindow);
                Check(otherWindow.AppListRect.Right == 0 && otherWindow.AppListRect.Bottom == 0,
                    "Different taskbars never share cached geometry");

                var otherChild = Snapshot();
                otherChild.TrayHwnd = (IntPtr)5;
                MarkFailed(otherChild);
                Preserve(previous, otherChild);
                Check(otherChild.AppListRect.Right == 0 && otherChild.AppListRect.Bottom == 0,
                    "Changed Explorer child handles reject stale geometry");

                var legacyEmpty = Snapshot();
                Preserve(previous, legacyEmpty);
                Check(Refresh(previous, legacyEmpty), "Non-UIA empty geometry is not treated as a UIA failure");

                var noBaseline = Snapshot();
                var firstFailure = Snapshot();
                MarkFailed(firstFailure);
                Preserve(noBaseline, firstFailure);
                Check(firstFailure.AppListRect.Right == 0 && firstFailure.AppListRect.Bottom == 0,
                    "Initial failed read has no geometry to restore");
            }
            return checks;
        }
    }
}
