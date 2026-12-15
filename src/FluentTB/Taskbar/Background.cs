using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;
using System.Threading;
using System.Windows;

namespace FluentTB
{
    public class Background
    {
        public MainWindow mw;
        private int _infrequentCount = 0;
        private bool _nativeAutoHideActive;
        private bool _cursorReadFailureLogged;

        public Background(MainWindow owner)
        {
            mw = owner;
        }

        public void DoWork(object sender, DoWorkEventArgs e)
        {
            mw.interaction.AddLog("Background worker started.");
            var worker = (BackgroundWorker)sender;

            while (!worker.CancellationPending)
            {
                try
                {
                    RunInfrequentTasks();
                    RunPerTickTasks();
                }
                catch (TypeInitializationException ex)
                {
                    mw.interaction.AddLog($"TypeInitializationException: {ex.Message}\n{ex.InnerException?.Message}");
                    TaskbarDiagnostics.LogCrash("Background.DoWork TypeInitializationException", ex);
                    throw;
                }
                catch (Exception ex)
                {
                    mw.interaction.AddLog($"Background tick error: {ex.Message}");
                    TaskbarDiagnostics.Log($"Background tick error: {ex.GetType().Name}: {ex.Message}");
                }

                Thread.Sleep(100);
            }

            e.Cancel = true;
            mw.interaction.AddLog("Background worker cancelled.");
        }

        private void RunInfrequentTasks()
        {
            if (++_infrequentCount < 10) return;
            _infrequentCount = 0;

            foreach (IntPtr hwnd in Interaction.GetTopLevelWindows())
            {
                var cls = new StringBuilder(1024);
                var title = new StringBuilder(1024);

                try
                {
                    LocalPInvoke.GetClassName(hwnd, cls, 1024);
                    LocalPInvoke.GetWindowText(hwnd, title, 1024);

                    if (cls.ToString().Contains("HwndWrapper[FluentTB.exe") &&
                        title.ToString() == "FluentTB_SettingsRequest")
                    {
                        mw.Dispatcher.Invoke(() =>
                        {
                            if (mw.Visibility != Visibility.Visible)
                                mw.ShowMenuItem_Click(null, null);
                        });

                        LocalPInvoke.SetWindowText(hwnd, "FluentTB");
                    }
                }
                catch
                {
                }
            }

            mw.Dispatcher.Invoke(() => mw.TrayIconCheck());
        }

        private void RunPerTickTasks()
        {
            List<Types.Taskbar> taskbars;
            Types.Settings settings;
            bool shellDirty;

            lock (mw.TaskbarStateLock)
            {
                if (mw.activeSettings == null || !mw.RuntimeSettings(mw.activeSettings).TaskbarShapeEnabled)
                    return;

                settings = mw.RuntimeSettings(mw.activeSettings);
                taskbars = CloneTaskbarList(mw.taskbarDetails);

                shellDirty = mw.maximisedStateDirty;
                if (shellDirty)
                    mw.maximisedStateDirty = false;
            }

            if (taskbars.Count == 0)
                return;

            // Windows' native auto-hide and SetWindowRgn are incompatible.  Reset
            // once when it is enabled, then suspend changes until Explorer's
            // auto-hide setting is turned off again. This prevents the persistent
            // flickering documented by RoundedTB.
            if (Interaction.IsAutoHideEnabled())
            {
                if (!_nativeAutoHideActive)
                {
                    _nativeAutoHideActive = true;
                    foreach (Types.Taskbar taskbar in taskbars)
                        Taskbar.ResetTaskbar(taskbar, settings);
                    mw.interaction.AddLog("Windows native auto-hide is enabled; taskbar styling is suspended.");
                }
                return;
            }

            if (_nativeAutoHideActive)
            {
                _nativeAutoHideActive = false;
                shellDirty = true;
                mw.interaction.AddLog("Windows native auto-hide was disabled; taskbar styling resumed.");
            }

            bool centredBefore = settings.IsCentred;
            settings.IsCentred = PlatformCapabilities.Current.IsWindows11 && Taskbar.CheckIfCentred();
            bool centredChanged = settings.IsCentred != centredBefore;
            bool anyChange = false;

            if (Taskbar.TaskbarCountOrHandleChanged(taskbars.Count, taskbars[0].TaskbarHwnd))
            {
                taskbars = Taskbar.GenerateTaskbarInfo();
                mw.interaction.AddLog("Taskbar layout changed; regenerated info.");
                anyChange = true;
            }

            var globalSettings = settings;
            for (int i = 0; i < taskbars.Count; i++)
            {
                Types.Taskbar tb = taskbars[i];
                settings = PlatformCapabilities.Current.EffectiveSettings(MonitorShape.Resolve(globalSettings, tb.MonitorKey));

                if (tb.TaskbarHwnd == IntPtr.Zero || tb.AppListHwnd == IntPtr.Zero)
                {
                    taskbars = Taskbar.GenerateTaskbarInfo();
                    mw.interaction.AddLog("Stale taskbar handle; regenerated info.");
                    anyChange = true;
                    break;
                }

                Types.Taskbar fresh;
                try
                {
                    fresh = Taskbar.GetQuickTaskbarRects(
                        tb.TaskbarHwnd, tb.TrayHwnd, tb.AppListHwnd);
                }
                catch
                {
                    continue;
                }

                Taskbar.PreserveContentOnReadFailure(tb, fresh);
                bool wasIgnored = tb.Ignored;
                bool geometryChanged = Taskbar.TaskbarRefreshRequired(tb, fresh, settings.IsDynamic);
                if (tb.TaskbarRect.Left != fresh.TaskbarRect.Left || tb.TaskbarRect.Top != fresh.TaskbarRect.Top || shellDirty)
                {
                    string monitorKey = MonitorCatalog.KeyForWindow(tb.TaskbarHwnd);
                    if (tb.MonitorKey != monitorKey)
                    {
                        tb.MonitorKey = monitorKey;
                        settings = PlatformCapabilities.Current.EffectiveSettings(MonitorShape.Resolve(globalSettings, monitorKey));
                        geometryChanged = true;
                    }
                }

                // Only enumerate top-level windows when the fill state can have changed.
                // When already filled and no shell/geometry event arrived, keep the
                // current filled state instead of treating "not checked" as "not filled".
                bool shouldFill = Taskbar.TaskbarShouldBeFilled(tb.TaskbarHwnd, settings);

                // #region agent log
                if (shellDirty || wasIgnored)
                {
                    DebugLog.Write("Background.cs:fill", "fill-state check",
                        new { i, shellDirty, wasIgnored, shouldFill, settings.FillOnMaximise },
                        "E");
                }
                // #endregion

                if (shouldFill)
                {
                    // The media widget still needs current placement when the
                    // taskbar is filled for a maximised window.
                    if (geometryChanged)
                    {
                        tb.TaskbarRect = fresh.TaskbarRect;
                        tb.AppListRect = fresh.AppListRect;
                        tb.TrayRect = fresh.TrayRect;
                        tb.WidgetsRect = fresh.WidgetsRect;
                        tb.ScaleFactor = fresh.ScaleFactor;
                        anyChange = true;
                    }
                    if (!wasIgnored)
                    {
                        Taskbar.ResetTaskbar(tb, settings);
                        tb.Ignored = true;
                        anyChange = true;
                    }

                    taskbars[i] = tb;
                    continue;
                }

                if (wasIgnored)
                {
                    tb.Ignored = false;
                    anyChange = true;
                }

                if (settings.ShowTrayOnHover && Taskbar.HasTrayBounds(fresh))
                {
                    if (LocalPInvoke.GetCursorPos(out LocalPInvoke.POINT cursor))
                    {
                        _cursorReadFailureLogged = false;
                        settings.ShowTray = ResolveTrayVisibility(settings, fresh, cursor);
                    }
                    else
                    {
                        settings.ShowTray = !tb.TrayHidden;
                        if (!_cursorReadFailureLogged)
                        {
                            mw.interaction.AddLog("Unable to read the cursor position for tray hover.");
                            _cursorReadFailureLogged = true;
                        }
                    }
                }

                // TaskbarAl can change before Explorer has reported a new task-list
                // rectangle.  Treat the alignment transition itself as a redraw
                // trigger, otherwise FluentTB can keep the old left-aligned region
                // until a separate icon-layout change happens.
                bool canDrawDynamic = settings.IsDynamic && Taskbar.CanUseDynamicTaskbar(fresh) &&
                    (!settings.ShowTray || Taskbar.HasTrayBounds(fresh));
                bool trayVisibilityChanged = canDrawDynamic && tb.TrayHidden == settings.ShowTray;
                bool needsRedraw = geometryChanged || centredChanged || tb.Ignored || shellDirty || wasIgnored || trayVisibilityChanged;
                if (!needsRedraw)
                {
                    taskbars[i] = tb;
                    continue;
                }

                tb.Ignored = false;
                tb.TaskbarRect = fresh.TaskbarRect;
                tb.AppListRect = fresh.AppListRect;
                tb.TrayRect = fresh.TrayRect;
                tb.WidgetsRect = fresh.WidgetsRect;
                tb.ClockRect = fresh.ClockRect;
                tb.ClockHwnd = fresh.ClockHwnd;
                tb.ScaleFactor = fresh.ScaleFactor;

                int gap = Taskbar.IsHorizontal(fresh)
                    ? fresh.TrayRect.Left - fresh.AppListRect.Right
                    : fresh.TrayRect.Top - fresh.AppListRect.Bottom;
                bool useDynamic = settings.IsDynamic && Taskbar.CanUseDynamicTaskbar(tb);

                // #region agent log
                if (needsRedraw)
                {
                    bool dynamicValid = Taskbar.CheckDynamicUpdateIsValid(tb, fresh);
                    DebugLog.Write("Background.cs:route", "taskbar update routing",
                        new
                        {
                            i,
                            settings.IsDynamic,
                            settings.IsCentred,
                            gap,
                            gapThreshold = tb.ScaleFactor * 25,
                            useDynamic,
                            dynamicValid,
                            appListRight = fresh.AppListRect.Right,
                            trayLeft = fresh.TrayRect.Left,
                            taskbarWidth = fresh.TaskbarRect.Right - fresh.TaskbarRect.Left
                        },
                        useDynamic ? "B" : "A");
                }
                // #endregion

                if (!useDynamic)
                {
                    Taskbar.UpdateSimpleTaskbar(tb, settings, forceAccentReset: wasIgnored);
                    if (_infrequentCount == 0)
                        mw.interaction.AddLog($"Taskbar[{i}] updated (simple). Gap={gap}, forceReset={wasIgnored}");
                }
                else
                {
                    if (!Taskbar.UpdateDynamicTaskbar(tb, settings, forceAccentReset: wasIgnored))
                        Taskbar.UpdateSimpleTaskbar(tb, settings, forceAccentReset: wasIgnored);
                    if (_infrequentCount == 0)
                        mw.interaction.AddLog($"Taskbar[{i}] updated (dynamic). Gap={gap}, forceReset={wasIgnored}");
                }

                taskbars[i] = tb;
                anyChange = true;
            }

            settings = globalSettings;
            if (!anyChange && !centredChanged)
                return;

            mw.SyncTaskbarShadows(taskbars, settings);

            lock (mw.TaskbarStateLock)
            {
                if (anyChange)
                    mw.taskbarDetails = taskbars;

                if (centredChanged && mw.activeSettings != null)
                    mw.activeSettings.IsCentred = settings.IsCentred;
            }
        }

        internal static bool ResolveTrayVisibility(Types.Settings settings, Types.Taskbar taskbar, LocalPInvoke.POINT cursor)
        {
            if (!settings.ShowTrayOnHover || !Taskbar.HasTrayBounds(taskbar))
                return settings.ShowTray;
            var tray = taskbar.TrayRect;
            return cursor.x >= tray.Left && cursor.x < tray.Right &&
                   cursor.y >= tray.Top && cursor.y < tray.Bottom;
        }

        private static List<Types.Taskbar> CloneTaskbarList(IEnumerable<Types.Taskbar> source)
        {
            var result = new List<Types.Taskbar>();
            if (source == null)
                return result;

            foreach (Types.Taskbar taskbar in source)
            {
                Types.Taskbar clone = CloneTaskbar(taskbar);
                if (clone != null)
                    result.Add(clone);
            }

            return result;
        }

        private static Types.Taskbar CloneTaskbar(Types.Taskbar taskbar)
        {
            if (taskbar == null)
                return null;

            return new Types.Taskbar
            {
                MonitorKey = taskbar.MonitorKey,
                TaskbarHwnd = taskbar.TaskbarHwnd,
                TrayHwnd = taskbar.TrayHwnd,
                AppListHwnd = taskbar.AppListHwnd,
                TaskbarRect = taskbar.TaskbarRect,
                TrayRect = taskbar.TrayRect,
                AppListRect = taskbar.AppListRect,
                WidgetsRect = taskbar.WidgetsRect,
                WidgetsHwnd = taskbar.WidgetsHwnd,
                ClockRect = taskbar.ClockRect,
                ClockHwnd = taskbar.ClockHwnd,
                RecoveryHrgn = taskbar.RecoveryHrgn,
                ScaleFactor = taskbar.ScaleFactor,
                TaskbarRes = taskbar.TaskbarRes,
                Ignored = taskbar.Ignored,
                TrayHidden = taskbar.TrayHidden,
                AppListWidth = taskbar.AppListWidth,
                TaskbarEffectWindow = taskbar.TaskbarEffectWindow,
                EffectiveRegion = taskbar.EffectiveRegion
            };
        }
    }
}
