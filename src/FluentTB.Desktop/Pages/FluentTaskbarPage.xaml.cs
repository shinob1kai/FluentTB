using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using FluentTB;
using FluentTB.Integration;
using FluentTB.Public;

namespace FluentFlyoutWPF.Pages;

public partial class FluentTaskbarPage : Page, INotifyPropertyChanged
{
    public Types.Settings Settings { get; private set; } = null!;
    public Types.Settings Shape { get; private set; } = null!;
    public List<MonitorChoice> Monitors { get; private set; } = [];
    private MonitorChoice? selectedMonitor;
    private bool ready;
    private readonly DeferredSettingsSave autoSave;
    public bool ShellDynamicSupported => PlatformCapabilities.Current.DynamicTaskbar;
    public bool CanSetTrayVisibility => ShellDynamicSupported && !Settings.ShowTrayOnHover;
    public bool ShowTrayOnHover
    {
        get => Settings.ShowTrayOnHover;
        set { Settings.ShowTrayOnHover = value; Changed(nameof(ShowTrayOnHover)); Changed(nameof(CanSetTrayVisibility)); }
    }
    public bool DynamicSupported => PlatformCapabilities.Current.DynamicTaskbar && CanEditShape;
    public Visibility Windows10NoticeVisibility => PlatformCapabilities.Current.IsWindows10Preview ? Visibility.Visible : Visibility.Collapsed;
    public bool IsSpecificMonitor => !string.IsNullOrEmpty(selectedMonitor?.Key);
    public bool CanEditShape => !IsSpecificMonitor || UseMonitorOverride;
    public MonitorChoice? SelectedMonitor
    {
        get => selectedMonitor;
        set { FlushShape(); selectedMonitor = value; SelectShape(); ChangedAll(); }
    }
    public bool UseMonitorOverride
    {
        get => IsSpecificMonitor && Settings.MonitorShapes.ContainsKey(selectedMonitor!.Key);
        set
        {
            if (!IsSpecificMonitor) return;
            if (value) Settings.MonitorShapes[selectedMonitor!.Key] = MonitorShape.From(Shape);
            else Settings.MonitorShapes.Remove(selectedMonitor!.Key);
            SelectShape(); ChangedAll();
        }
    }
    public bool DynamicEnabled { get => PlatformCapabilities.Current.DynamicTaskbar && Shape.IsDynamic; set { if (DynamicSupported) Shape.IsDynamic = value; } }
    public bool ShapeEnabled { get => Settings.TaskbarShapeEnabled; set { Settings.TaskbarShapeEnabled = value; Changed(nameof(ShapeEnabled)); } }
    public bool BatteryProfileEnabled { get => Settings.BatteryProfileEnabled; set { Settings.BatteryProfileEnabled = value; Changed(nameof(BatteryProfileEnabled)); } }
    private int margin;
    public double MarginValue { get => margin; set { margin = (int)Math.Round(value); Changed(nameof(MarginValue)); } }
    public double Radius { get => Shape.CornerRadius; set { Shape.CornerRadius = (int)Math.Round(value); Changed(nameof(Radius)); } }
    private bool independentMargins;
    public bool IndependentMargins
    {
        get => independentMargins;
        set { independentMargins = value; Changed(nameof(IndependentMargins)); }
    }
    public event PropertyChangedEventHandler? PropertyChanged;
    private void Changed(string name) => PropertyChanged?.Invoke(this, new(name));
    private void ChangedAll() => Changed("");

    public FluentTaskbarPage()
    {
        ReloadDraft();
        InitializeComponent(); DataContext = this;
        autoSave = new DeferredSettingsSave(SavePendingChanges);
        Loaded += (_, _) => { ReloadDraft(); ready = true; };
        IsVisibleChanged += (_, _) => { if (ready && !IsVisible) autoSave.Flush(); };
        Unloaded += (_, _) => { if (ready) autoSave.Flush(); ready = false; };
    }
    private void ReloadDraft()
    {
        bool wasReady = ready; ready = false;
        string key = selectedMonitor?.Key ?? "";
        Settings = TaskbarIntegration.Engine.activeSettings.Clone();
        Settings.MonitorShapes ??= new();
        if (Settings.BatteryShape == null) {
            Settings.BatteryShape = MonitorShape.From(Settings);
            if (Settings.BatteryShape.MarginBasic == -384) Settings.BatteryShape.MarginBasic = Settings.MarginTop;
        }
        Monitors = [new MonitorChoice { Key = "", Label = System.Windows.Application.Current.TryFindResource("FtbAllMonitors") as string ?? "All monitors (defaults)" }];
        Monitors.AddRange(MonitorCatalog.GetMonitors().Where(m => !string.IsNullOrEmpty(m.Key)).DistinctBy(m => m.Key));
        selectedMonitor = Monitors.FirstOrDefault(m => m.Key == key) ?? Monitors[0];
        SelectShape(); ChangedAll(); ready = wasReady;
    }
    private void SelectShape()
    {
        if (Settings == null) return;
        Shape = IsSpecificMonitor ? MonitorShape.Resolve(Settings, selectedMonitor!.Key) : Settings;
        IndependentMargins = Shape.MarginBasic == -384;
        margin = IndependentMargins ? Shape.MarginTop : Shape.MarginBasic;
    }
    private void FlushShape()
    {
        if (Shape == null || !CanEditShape) return;
        Shape.MarginBasic = IndependentMargins ? -384 : margin;
        if (IsSpecificMonitor) Settings.MonitorShapes[selectedMonitor!.Key] = MonitorShape.From(Shape);
    }
    private void Settings_SourceUpdated(object sender, DataTransferEventArgs e)
    {
        if (!ready || ReferenceEquals(e.TargetObject, MonitorSelector)) return;
        autoSave.Queue();
    }
    private bool SavePendingChanges()
    {
        FlushShape();
        try
        {
            TaskbarIntegration.Engine.PreviewHostedSettings(Settings);
            TaskbarIntegration.Engine.ConfirmSettingsPreview();
            ReloadDraft();
            SaveStatus.SetResourceReference(TextBlock.TextProperty, "FtbSaved");
            return true;
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            TaskbarIntegration.Engine.CancelSettingsPreview();
            ReloadDraft();
            SaveStatus.SetResourceReference(TextBlock.TextProperty, "FtbSaveFailed");
            MessageBox.Show($"{FindResource("FtbSaveFailed")}\n{ex.Message}", "FluentTB", MessageBoxButton.OK, MessageBoxImage.Error);
            return true;
        }
    }
    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        autoSave.Flush(); ReloadDraft();
    }
}
