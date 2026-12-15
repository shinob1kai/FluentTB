using System;

namespace FluentTB
{
    public partial class MainWindow
    {
        private PowerSource powerSource;
        private bool? previewBattery;
        public bool OnBattery => powerSource?.OnBattery == true;
        public Types.Settings RuntimeSettings(Types.Settings saved) => PlatformCapabilities.Current.EffectiveSettings(
            BatteryShapeProfile.Resolve(saved, previewBattery ?? OnBattery));
        private void PowerSourceChanged()
        {
            if (IsPreviewActive) CancelSettingsPreview();
            else ApplyHostedSettings(activeSettings.Clone());
        }
        private readonly SettingsPreview preview = new SettingsPreview();
        private System.Windows.Threading.DispatcherTimer previewTimer;
        public bool IsPreviewActive => preview.IsActive;
        public Types.Settings SettingsToPersist => (preview.Baseline ?? activeSettings).Clone();
        public event EventHandler PreviewEnded;
        public void PreviewHostedSettings(Types.Settings settings, bool? battery = null)
        {
            preview.Begin(activeSettings, Environment.TickCount64);
            previewBattery = battery;
            if (previewTimer == null)
            {
                previewTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
                previewTimer.Tick += (s, e) => { if (preview.IsExpired(Environment.TickCount64)) CancelSettingsPreview(); };
            }
            previewTimer.Start();
            try { ApplyHostedSettings(settings); }
            catch { CancelSettingsPreview(); throw; }
        }
        public void ConfirmSettingsPreview()
        {
            if (!preview.IsActive) return;
            // Preserve the last confirmed state across application restarts.
            System.IO.File.WriteAllText(configPath + ".previous", Newtonsoft.Json.JsonConvert.SerializeObject(preview.Baseline));
            if (!interaction.TryWriteJSON(activeSettings.Clone())) throw new System.IO.IOException("Unable to save confirmed settings.");
            preview.Confirm(); previewTimer?.Stop();
            previewBattery = null;
            ApplyHostedSettings(activeSettings.Clone());
            PreviewEnded?.Invoke(this, EventArgs.Empty);
        }
        public void CancelSettingsPreview()
        {
            var original = preview.Cancel(); previewTimer?.Stop();
            previewBattery = null;
            if (original == null) return;
            ApplyHostedSettings(original);
            PreviewEnded?.Invoke(this, EventArgs.Empty);
        }
        public void PreviewPreviousSettings()
        {
            CancelSettingsPreview();
            var previous = preview.Previous;
            if (previous == null && System.IO.File.Exists(configPath + ".previous"))
                previous = Newtonsoft.Json.JsonConvert.DeserializeObject<Types.Settings>(System.IO.File.ReadAllText(configPath + ".previous"));
            if (previous != null) PreviewHostedSettings(previous);
        }

        public Types.Settings SettingsForTaskbar(IntPtr window)
        {
            lock (TaskbarStateLock) return PlatformCapabilities.Current.EffectiveSettings(MonitorShape.Resolve(RuntimeSettings(activeSettings), MonitorCatalog.KeyForWindow(window)));
        }

        public void SetTaskbarShapeEnabled(bool enabled)
        {
            var settings = activeSettings.Clone();
            settings.TaskbarShapeEnabled = enabled;
            ApplyHostedSettings(settings);
        }

        public void ApplyHostedSettings(Types.Settings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            pendingSettings = settings.Clone();
            bool independent = settings.MarginBasic == -384;
            marginSlider.IsEnabled = marginInput.IsEnabled = !independent;
            mTopInput.IsEnabled = mLeftInput.IsEnabled = mBottomInput.IsEnabled = mRightInput.IsEnabled = independent;
            marginInput.Text = independent ? "Advanced" : settings.MarginBasic.ToString();
            mTopInput.Text = settings.MarginTop.ToString();
            mBottomInput.Text = settings.MarginBottom.ToString();
            mLeftInput.Text = settings.MarginLeft.ToString();
            mRightInput.Text = settings.MarginRight.ToString();
            cornerRadiusInput.Text = settings.CornerRadius.ToString();
            dynamicCheckBox.IsChecked = settings.IsDynamic;
            showTrayCheckBox.IsChecked = settings.ShowTray;
            showTrayOnHoverCheckBox.IsChecked = settings.ShowTrayOnHover;
            fillMaximisedCheckBox.IsChecked = settings.FillOnMaximise;
            fillAltTabCheckBox.IsChecked = settings.FillOnTaskSwitch;
            compositionFixCheckBox.IsChecked = settings.CompositionCompat;
            widgetsCheckBox.IsChecked = settings.ShowWidgets;
            ApplyButton_Click(null, null);
        }
    }
}
