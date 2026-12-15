using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace FluentTB.Public;

public partial class PreferencesPage : Page
{
    public PreferencesPage()
    {
        InitializeComponent();
        var codes = new[] { "system", "en-US", "ar", "ca", "zh-CN", "zh-TW", "hr", "cs", "nl", "fi", "fr", "de", "he", "hi", "hu", "id", "it", "ja", "ko", "pl", "pt-BR", "ru", "sk", "es", "ta", "th", "tr", "uk", "vi" };
        foreach (var code in codes)
            LanguagePicker.Items.Add(new ComboBoxItem { Content = code == "system" ? "System" : CultureInfo.GetCultureInfo(code).NativeName, Tag = code });
        LanguagePicker.SelectedIndex = Math.Max(0, Array.IndexOf(codes, App.Settings.Language));
        LanguagePicker.SelectionChanged += LanguageChanged;
    }

    private void LanguageChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LanguagePicker.SelectedItem is not ComboBoxItem item || item.Tag is not string code) return;
        var previous = App.Settings.Language;
        App.Settings.Language = code;
        try
        {
            App.Settings.Save();
            App.ApplyLanguage();
            StatusText.SetResourceReference(TextBlock.TextProperty, "FtbLanguageSaved");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            App.Settings.Language = previous;
            LanguagePicker.SelectionChanged -= LanguageChanged;
            foreach (ComboBoxItem option in LanguagePicker.Items)
                if ((string)option.Tag == previous) { LanguagePicker.SelectedItem = option; break; }
            LanguagePicker.SelectionChanged += LanguageChanged;
            StatusText.Text = ex.Message;
            MessageBox.Show(ex.Message, "FluentTB", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
