using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using FluentTB;
using FluentTB.Integration;

namespace FluentFlyoutWPF.Pages;

public partial class DiagnosticsPage : Page
{
    private bool busy;
    public DiagnosticsPage() { InitializeComponent(); Loaded += async (_, _) => await Refresh(); }
    private async Task Refresh()
    {
        if (busy) return;
        busy = true; RefreshButton.IsEnabled = RecoveryButton.IsEnabled = ExportButton.IsEnabled = false;
        try
        {
            string state = TaskbarIntegration.Engine.DiagnosticSnapshot();
            string files = await Task.Run(() => InstallationHealth.Check(AppContext.BaseDirectory));
            Report.Text = state + Environment.NewLine + files;
            ExportButton.IsEnabled = true;
        }
        catch (Exception ex) { Report.Text = "Diagnostics unavailable: " + ex.GetType().Name; }
        finally { busy = false; RefreshButton.IsEnabled = RecoveryButton.IsEnabled = true; }
    }
    private async void Refresh_Click(object sender, RoutedEventArgs e) => await Refresh();
    private async void Recover_Click(object sender, RoutedEventArgs e)
    {
        RecoveryButton.IsEnabled = false;
        TaskbarIntegration.Engine.RecoverTaskbars();
        await Task.Delay(500);
        await Refresh();
    }
    private void Export_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog { FileName = "FluentTB-diagnostics.txt", Filter = "Text (*.txt)|*.txt" };
        if (dialog.ShowDialog() != true) return;
        try { File.WriteAllText(dialog.FileName, Report.Text); }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        { System.Windows.MessageBox.Show(ex.GetType().Name, "FluentTB"); }
    }
}
