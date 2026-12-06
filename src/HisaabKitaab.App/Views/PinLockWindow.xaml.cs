using System.Windows;
using System.Windows.Input;
using HisaabKitaab.Core.Helpers;
using HisaabKitaab.Core.Interfaces;
using Wpf.Ui.Controls;

namespace HisaabKitaab.App.Views;

public partial class PinLockWindow : Window
{
    private readonly string? _expectedUsername;
    private readonly string? _pinHash;
    private readonly string? _pinSalt;
    private readonly string _incorrectMsg;

    public PinLockWindow(string? pinHash, string? pinSalt, ILocalizationService loc, string? expectedUsername = null)
    {
        InitializeComponent();
        _expectedUsername = expectedUsername;
        _pinHash = pinHash;
        _pinSalt = pinSalt;

        if (!string.IsNullOrWhiteSpace(_expectedUsername))
        {
            UsernameBox.Visibility = Visibility.Visible;
            UsernameBox.PlaceholderText = loc.GetString("LabelUsername");
            TitleText.Text = loc.GetString("SectionAccountSecurity");
            Height = 390;
            Loaded += (_, _) => UsernameBox.Focus();
        }
        else
        {
            TitleText.Text = loc.GetString("PinPromptTitle");
            Loaded += (_, _) => PinBox.Focus();
        }

        UnlockButton.Content = loc.GetString("PinUnlockBtn");
        _incorrectMsg = loc.GetString("PinIncorrect");
    }

    private void OnUnlockClick(object sender, RoutedEventArgs e) => TryUnlock();

    private void OnPinKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) TryUnlock();
    }

    private void TryUnlock()
    {
        var usernameOk = string.IsNullOrWhiteSpace(_expectedUsername)
            || string.Equals(UsernameBox.Text?.Trim(), _expectedUsername.Trim(), StringComparison.OrdinalIgnoreCase);

        if (usernameOk && PinHasher.VerifyPin(PinBox.Password, _pinHash, _pinSalt))
        {
            DialogResult = true;
            Close();
        }
        else
        {
            ErrorText.Text = _incorrectMsg;
            ErrorText.Visibility = Visibility.Visible;
            PinBox.Password = string.Empty;
            if (!string.IsNullOrWhiteSpace(_expectedUsername))
                UsernameBox.Focus();
            else
                PinBox.Focus();
        }
    }
}
