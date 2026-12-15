using System.Windows;
using System.Windows.Controls;
using FluentTB.Release;
namespace FluentTB.Public;
public partial class HomePage : Page
{
    public HomePage()
    {
        InitializeComponent();
        UpdateStatusText.SetResourceReference(TextBlock.TextProperty, "FtbHomeNotChecked");
        Loaded += (_, _) => TaskbarStatusText.SetResourceReference(TextBlock.TextProperty, FluentTB.Integration.TaskbarIntegration.Engine.activeSettings.TaskbarShapeEnabled ? "Enabled" : "Disabled");
        Loaded += (_, _) => LockStatusText.SetResourceReference(TextBlock.TextProperty, App.Settings.Enabled ? "Enabled" : "Disabled");
    }
    private async void CheckForUpdates_Click(object sender, RoutedEventArgs e)
    {
        CheckButton.IsEnabled = false;
        UpdateStatusText.SetResourceReference(TextBlock.TextProperty, "CheckingForUpdates");
        try { UpdateStatusText.Text = await AppRelease.CheckAsync(App.German); LastCheckedText.Text = string.Format((string)FindResource("LastChecked"), DateTime.Now.ToString("g")); }
        finally { CheckButton.IsEnabled = true; }
    }
    private void ViewUpdates_Click(object sender, RoutedEventArgs e) => AppRelease.OpenReleases();
    private void Taskbar_Click(object sender, RoutedEventArgs e) => ((SettingsWindow)Window.GetWindow(this)).Navigate(typeof(FluentFlyoutWPF.Pages.FluentTaskbarPage));
    private void LockKeys_Click(object sender, RoutedEventArgs e) => ((SettingsWindow)Window.GetWindow(this)).Navigate(typeof(LockPage));
}
