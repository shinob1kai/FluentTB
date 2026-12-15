using System;
using System.Text;
using System.Windows.Interop;

namespace FluentTB
{
    public partial class MainWindow
    {
        private bool recoveryPending;
        private string recoveryStatus = "Not requested";
        public void RecoverTaskbars()
        {
            CancelSettingsPreview();
            recoveryPending = true;
            recoveryStatus = "Queued";
            _workerRestartPending = false;
            if (taskbarThread.IsBusy) taskbarThread.CancelAsync();
            else CompleteTaskbarRecovery();
        }
        private void CompleteTaskbarRecovery()
        {
            recoveryPending = false;
            try
            {
                ResetAllTaskbarRegions();
                CloseTaskbarShadows();
                lock (TaskbarStateLock) { taskbarDetails = Taskbar.GenerateTaskbarInfo(); maximisedStateDirty = true; }
                IntPtr window = new WindowInteropHelper(this).Handle;
                bool shellHookReady = false;
                if (window != IntPtr.Zero)
                {
                    LocalPInvoke.DeregisterShellHookWindow(window);
                    shellHookReady = LocalPInvoke.RegisterShellHookWindow(window);
                }
                wheelVolume?.Dispose();
                ApplyHostedSettings(activeSettings.Clone());
                recoveryStatus = shellHookReady ? "Reinitialized" : "Reinitialized; shell hook unavailable";
                interaction.AddLog("Taskbar connection manually reinitialized.");
            }
            catch (Exception ex)
            {
                recoveryStatus = "Failed: " + ex.GetType().Name;
                interaction.AddLog("Taskbar recovery " + recoveryStatus);
            }
        }
        public string DiagnosticSnapshot()
        {
            var text = new StringBuilder();
            text.AppendLine("FluentTB diagnostics — " + DateTimeOffset.UtcNow.ToString("u"));
            text.AppendLine("App: " + System.Diagnostics.FileVersionInfo.GetVersionInfo(typeof(MainWindow).Assembly.Location).FileVersion);
            text.AppendLine("Windows: " + Environment.OSVersion.Version + "; architecture: " + System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture);
            var effective = RuntimeSettings(activeSettings);
            text.AppendLine("Battery power: " + OnBattery + "; battery profile: " + (OnBattery && activeSettings.BatteryProfileEnabled));
            text.AppendLine("Shape enabled: " + effective.TaskbarShapeEnabled + "; native auto-hide pause: " + Interaction.IsAutoHideEnabled());
            text.AppendLine("Preview: " + IsPreviewActive + "; worker active: " + taskbarThread.IsBusy + "; recovery queued: " + recoveryPending);
            text.AppendLine("External TranslucentTB detected: " + Interaction.IsTranslucentTBRunning());
            text.AppendLine("Last recovery: " + recoveryStatus);
            var monitors = MonitorCatalog.GetMonitors();
            lock (TaskbarStateLock)
            {
                text.AppendLine("Detected taskbars: " + taskbarDetails.Count);
                for (int i = 0; i < monitors.Length; i++)
                {
                    var monitor = monitors[i];
                    var shape = MonitorShape.Resolve(effective, monitor.Key);
                    text.AppendLine($"Monitor {i + 1}: {monitor.Label}; override: {effective.MonitorShapes.ContainsKey(monitor.Key)}; dynamic: {shape.IsDynamic}; radius: {shape.CornerRadius}; margin: {shape.MarginBasic}");
                    foreach (var bar in taskbarDetails)
                        if (bar.MonitorKey == monitor.Key)
                            text.AppendLine($"  Taskbar: {bar.TaskbarRect.Right - bar.TaskbarRect.Left}x{bar.TaskbarRect.Bottom - bar.TaskbarRect.Top}; DPI scale: {bar.ScaleFactor}; filled/paused: {bar.Ignored}");
                }
            }
            return text.ToString();
        }
    }
}
