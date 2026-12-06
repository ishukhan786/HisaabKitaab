using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HisaabKitaab.Core.Enums;
using HisaabKitaab.Core.Interfaces;
using Wpf.Ui.Appearance;

namespace HisaabKitaab.App.Services;

public class ThemeService : IThemeService
{
    private bool _hasAppliedOnce;
    public AppTheme CurrentTheme { get; private set; } = AppTheme.Light;
    public event EventHandler<AppTheme>? ThemeChanged;

    public void ApplyTheme(AppTheme theme)
    {
        if (_hasAppliedOnce && CurrentTheme == theme)
            return;

        _hasAppliedOnce = true;
        CurrentTheme = theme;

        var wpfUiTheme = theme == AppTheme.Dark
            ? ApplicationTheme.Dark
            : ApplicationTheme.Light;

        ApplicationThemeManager.Apply(wpfUiTheme);
        ApplicationAccentColorManager.Apply(Color.FromRgb(0x0F, 0x76, 0x6E), wpfUiTheme);

        var app = Application.Current;
        if (app is not null)
        {
            var dictUri = new Uri(
                theme == AppTheme.Dark
                    ? "pack://application:,,,/Themes/DarkTheme.xaml"
                    : "pack://application:,,,/Themes/LightTheme.xaml",
                UriKind.Absolute);

            var existingTheme = app.Resources.MergedDictionaries
                .Where(d => d.Source?.OriginalString.Contains("LightTheme.xaml", StringComparison.OrdinalIgnoreCase) == true
                         || d.Source?.OriginalString.Contains("DarkTheme.xaml", StringComparison.OrdinalIgnoreCase) == true)
                .ToList();

            // Add new dictionary before removing old so DynamicResource never resolves to null/black
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = dictUri });

            foreach (var d in existingTheme)
            {
                app.Resources.MergedDictionaries.Remove(d);
            }

            var existingShared = app.Resources.MergedDictionaries
                .FirstOrDefault(d => d.Source?.OriginalString.Contains("SharedStyles.xaml", StringComparison.OrdinalIgnoreCase) == true);

            if (existingShared is not null)
            {
                app.Resources.MergedDictionaries.Remove(existingShared);
                app.Resources.MergedDictionaries.Add(existingShared);
            }
            else
            {
                app.Resources.MergedDictionaries.Add(new ResourceDictionary
                {
                    Source = new Uri("pack://application:,,,/Themes/SharedStyles.xaml", UriKind.Absolute)
                });
            }

            if (app.MainWindow is not null)
            {
                app.MainWindow.SetResourceReference(Control.BackgroundProperty, "AppBackgroundBrush");
            }
        }

        ThemeChanged?.Invoke(this, theme);
    }
}
