using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using HisaabKitaab.App.ViewModels;

namespace HisaabKitaab.App.Views;

public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
        {
            await vm.LoadAsync();
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.S && DataContext is SettingsViewModel vm)
        {
            vm.SaveCommand.Execute(null);
            e.Handled = true;
        }
    }
}
