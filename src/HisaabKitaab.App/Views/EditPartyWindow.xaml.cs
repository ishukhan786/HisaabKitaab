using System.Windows;
using System.Windows.Input;
using HisaabKitaab.App.Services;

namespace HisaabKitaab.App.Views;

public partial class EditPartyWindow : Window
{
    public LocalizationService Loc { get; }
    public IReadOnlyList<string> CurrencyOptions { get; }
    public string EditName { get; set; }
    public string EditCurrency { get; set; }
    public int EditStartingSerial { get; set; }

    public EditPartyWindow(
        LocalizationService loc,
        IReadOnlyList<string> currencyOptions,
        string name,
        string currency,
        int startingSerial)
    {
        Loc = loc;
        CurrencyOptions = currencyOptions;
        EditName = name;
        EditCurrency = currency;
        EditStartingSerial = startingSerial;

        InitializeComponent();
        DataContext = this;
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => NameBox.Focus();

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

    private void OnSaveClick(object sender, RoutedEventArgs e) => TrySave();

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void TrySave()
    {
        if (string.IsNullOrWhiteSpace(EditName))
        {
            MessageBox.Show(Loc.GetString("MsgPartyNameRequired"), Loc.GetString("NavParties"), MessageBoxButton.OK, MessageBoxImage.Warning);
            NameBox.Focus();
            return;
        }

        DialogResult = true;
        Close();
    }
}
