using System.Windows;
using System.Windows.Input;
using HisaabKitaab.Core.Entities;
using HisaabKitaab.Core.Helpers;
using HisaabKitaab.Core.Interfaces;

namespace HisaabKitaab.App.Views;

public partial class LoginWindow : Window
{
    private readonly AppSettings _appSettings;
    private readonly ISettingsService _settingsService;
    private readonly ILocalizationService _loc;
    private readonly bool _isFirstTimeSetup;

    public LoginWindow(AppSettings appSettings, ISettingsService settingsService, ILocalizationService loc)
    {
        InitializeComponent();
        _appSettings = appSettings;
        _settingsService = settingsService;
        _loc = loc;
        _isFirstTimeSetup = string.IsNullOrEmpty(appSettings.PasswordHash);

        BusinessTitleText.Text = string.IsNullOrWhiteSpace(appSettings.BusinessName)
            ? "Hisaab Kitaab"
            : appSettings.BusinessName;

        UsernameLabel.Text = "Username";
        PasswordLabel.Text = "Password";
        UsernameBox.PlaceholderText = "Enter username";
        PasswordBox.PlaceholderText = "Enter password";
        ExitButton.Content = "Exit";

        if (_isFirstTimeSetup)
        {
            Title = "Account Setup — Login";
            SubtitleText.Text = "Create your username and password for app login";
            LoginButton.Content = "Save & Login";
        }
        else
        {
            Title = "Login";
            SubtitleText.Text = "Enter your password to continue";
            LoginButton.Content = "Login";
            if (!string.IsNullOrWhiteSpace(appSettings.Username))
            {
                UsernameBox.Text = appSettings.Username.Trim();
            }
        }

        Loaded += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(UsernameBox.Text))
                UsernameBox.Focus();
            else
                PasswordBox.Focus();
        };
    }

    private void OnUsernameKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        if (string.IsNullOrEmpty(PasswordBox.Password))
            PasswordBox.Focus();
        else
            _ = TryLoginAsync();
    }

    private void OnPasswordKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        _ = TryLoginAsync();
    }

    private void OnLoginClick(object sender, RoutedEventArgs e) => _ = TryLoginAsync();

    private void OnExitClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private async Task TryLoginAsync()
    {
        ErrorBanner.Visibility = Visibility.Collapsed;
        var username = UsernameBox.Text?.Trim() ?? string.Empty;
        var password = PasswordBox.Password ?? string.Empty;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
        {
            ShowError("Please enter both username and password.");
            if (string.IsNullOrWhiteSpace(username))
                UsernameBox.Focus();
            else
                PasswordBox.Focus();
            return;
        }

        if (_isFirstTimeSetup)
        {
            LoginButton.IsEnabled = false;
            try
            {
                var (hash, salt) = PinHasher.HashPin(password);
                _appSettings.Username = username;
                _appSettings.PasswordHash = hash;
                _appSettings.PasswordSalt = salt;
                _appSettings.IsPasswordEnabled = true;
                await _settingsService.SaveSettingsAsync(_appSettings);

                DialogResult = true;
                Close();
            }
            finally
            {
                LoginButton.IsEnabled = true;
            }
            return;
        }

        var usernameMatch = string.IsNullOrWhiteSpace(_appSettings.Username)
            || string.Equals(username, _appSettings.Username.Trim(), StringComparison.OrdinalIgnoreCase);

        if (usernameMatch && PinHasher.VerifyPin(password, _appSettings.PasswordHash, _appSettings.PasswordSalt))
        {
            DialogResult = true;
            Close();
        }
        else
        {
            ShowError("Invalid username or password.");
            PasswordBox.Password = string.Empty;
            PasswordBox.Focus();
        }
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorBanner.Visibility = Visibility.Visible;
    }
}
