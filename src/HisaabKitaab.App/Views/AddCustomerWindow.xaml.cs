using System.Windows;
using System.Windows.Input;
using HisaabKitaab.App.ViewModels;

namespace HisaabKitaab.App.Views;

public partial class AddCustomerWindow : Window
{
    private readonly CustomersKhataViewModel _vm;

    public AddCustomerWindow(CustomersKhataViewModel vm, bool isEdit = false)
    {
        InitializeComponent();
        _vm = vm;
        DataContext = vm;
        if (isEdit)
        {
            Title = vm.Loc.GetString("BtnSave");
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        NameBox.Focus();
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            DialogResult = false;
            Close();
        }
        else if (e.Key == Key.Enter)
        {
            e.Handled = true;
            TrySave();
        }
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        TrySave();
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void TrySave()
    {
        if (string.IsNullOrWhiteSpace(_vm.NewCustomerName))
        {
            MessageBox.Show(
                _vm.Loc.GetString("MsgCustomerNameRequired"),
                _vm.Loc.GetString("NavCustomersKhata"),
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            NameBox.Focus();
            return;
        }

        DialogResult = true;
        Close();
    }
}
