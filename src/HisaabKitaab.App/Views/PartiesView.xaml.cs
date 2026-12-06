using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using HisaabKitaab.App.ViewModels;

namespace HisaabKitaab.App.Views;

public partial class PartiesView : UserControl
{
    public PartiesView()
    {
        InitializeComponent();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is PartiesViewModel vm)
        {
            await vm.LoadAsync();
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.P && DataContext is PartiesViewModel vm)
        {
            vm.PrintSummaryCommand.Execute(null);
            e.Handled = true;
        }
    }
}
