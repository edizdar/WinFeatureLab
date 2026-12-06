using System.Windows;
using System.Windows.Threading;
using WinFeatureLab.Services;

namespace WinFeatureLab;

public partial class App : Application
{
    public App()
    {
        DispatcherUnhandledException += App_DispatcherUnhandledException;
    }

    private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        var title = LocalizationService.T("Beklenmeyen Hata", "Unexpected Error");
        var msg = LocalizationService.T(
            $"Uygulamada beklenmeyen bir hata oluştu:\n\n{e.Exception.Message}",
            $"An unexpected error occurred:\n\n{e.Exception.Message}");
        MessageBox.Show(msg, $"WinFeatureLab — {title}", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }

    public static void ApplyTheme(bool isDark)
    {
        var uri = new Uri(isDark ? "Themes/DarkTheme.xaml" : "Themes/LightTheme.xaml", UriKind.Relative);
        var dict = new ResourceDictionary { Source = uri };
        Current.Resources.MergedDictionaries.Clear();
        Current.Resources.MergedDictionaries.Add(dict);
    }
}
