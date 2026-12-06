using System.Reflection;
using System.Diagnostics;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HisaabKitaab.App.Services;
using HisaabKitaab.Core.Enums;
using HisaabKitaab.Core.Helpers;
using HisaabKitaab.Core.Interfaces;
using Microsoft.Win32;

namespace HisaabKitaab.App.ViewModels;

public partial class SettingsViewModel : ViewModelBase
{
    private readonly ISettingsService _settingsService;
    private readonly IBackupService _backupService;
    private readonly IGoogleDriveBackupService _googleDriveService;
    private readonly IExcelExportService _excelExport;
    private readonly IThemeService _themeService;
    private readonly IToastService _toast;

    public LocalizationService Loc { get; }

    [ObservableProperty] private string _businessName = "حساب کتاب";
    [ObservableProperty] private string? _logoPath;
    [ObservableProperty] private string _primaryCurrencyLabel = "درہم";
    [ObservableProperty] private string _secondaryCurrencyLabel = "روپے";
    [ObservableProperty] private decimal _defaultExchangeRate = 75.00m;
    [ObservableProperty] private string _baqayaFormula = BaqayaFormulaEvaluator.DefaultFormula;
    [ObservableProperty] private string? _printFooterNote;
    [ObservableProperty] private bool _useUrduNumerals;
    [ObservableProperty] private bool _useNaskhFont;
    [ObservableProperty] private bool _isDarkTheme;
    [ObservableProperty] private string? _backupFolderPath;
    [ObservableProperty] private bool _autoBackupOnExit = true;
    [ObservableProperty] private bool _isPasswordEnabled;
    [ObservableProperty] private string _username = string.Empty;
    [ObservableProperty] private string _newPassword = string.Empty;
    [ObservableProperty] private string _confirmPassword = string.Empty;
    [ObservableProperty] private string _lastBackupText = string.Empty;
    [ObservableProperty] private bool _hasGoogleDriveCredentials;
    [ObservableProperty] private bool _isGoogleDriveConnected;
    [ObservableProperty] private bool _googleDriveAutoBackup;
    [ObservableProperty] private bool _isGoogleDriveBusy;
    [ObservableProperty] private string _googleDriveStatusText = string.Empty;
    [ObservableProperty] private string _googleDriveLastBackupText = string.Empty;
    private bool _isLoadingGoogleDriveStatus;
    private int _backupOperationInProgress;

    public string AppVersion { get; } =
        $"ورژن {Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.5.0"}";

    public string DatabasePath => _backupService.DatabasePath;

    public SettingsViewModel(
        ISettingsService settingsService,
        IBackupService backupService,
        IGoogleDriveBackupService googleDriveService,
        IExcelExportService excelExport,
        ILocalizationService localizationService,
        IThemeService themeService,
        IToastService toast)
    {
        _settingsService = settingsService;
        _backupService = backupService;
        _googleDriveService = googleDriveService;
        _excelExport = excelExport;
        Loc = (LocalizationService)localizationService;
        _themeService = themeService;
        _toast = toast;
    }

    public async Task LoadAsync()
    {
        var s = await _settingsService.GetSettingsAsync();
        BusinessName = s.BusinessName;
        LogoPath = s.LogoPath;
        PrimaryCurrencyLabel = s.PrimaryCurrencyLabel;
        SecondaryCurrencyLabel = s.SecondaryCurrencyLabel;
        DefaultExchangeRate = s.DefaultExchangeRate;
        BaqayaFormula = s.BaqayaFormula;
        PrintFooterNote = s.PrintFooterNote;
        UseUrduNumerals = s.UseUrduNumerals;
        UseNaskhFont = string.Equals(s.FontPreference, "Naskh", StringComparison.OrdinalIgnoreCase);
        IsDarkTheme = string.Equals(s.ThemeMode, "Dark", StringComparison.OrdinalIgnoreCase);
        BackupFolderPath = s.BackupFolderPath;
        AutoBackupOnExit = s.AutoBackupOnExit;
        IsPasswordEnabled = s.IsPasswordEnabled;
        Username = s.Username ?? string.Empty;
        await RefreshLastBackupTextAsync();
        RefreshGoogleDriveStatus();
    }

    private void RefreshGoogleDriveStatus()
    {
        _isLoadingGoogleDriveStatus = true;
        try
        {
            var status = _googleDriveService.GetStatus();
            HasGoogleDriveCredentials = status.HasCredentials;
            IsGoogleDriveConnected = status.IsConnected;
            GoogleDriveAutoBackup = status.AutoBackupEnabled;

            GoogleDriveStatusText = status.IsConnected
                ? $"منسلک اکاؤنٹ: {status.ConnectedEmail}"
                : "گوگل ڈرائیو منسلک نہیں ہے (اپنا Gmail سائن ان کریں)";

            GoogleDriveLastBackupText = status.LastCloudBackupLocal.HasValue
                ? $"آخری کلاؤڈ بیک اپ: {status.LastCloudBackupLocal.Value:dd-MM-yyyy  hh:mm tt}"
                : "آخری کلاؤڈ بیک اپ: ابھی تک نہیں ہوا";
        }
        finally
        {
            _isLoadingGoogleDriveStatus = false;
        }
    }

    partial void OnGoogleDriveAutoBackupChanged(bool value)
    {
        if (_isLoadingGoogleDriveStatus) return;
        _googleDriveService.SetAutoBackupEnabled(value);
    }

    private async Task RefreshLastBackupTextAsync()
    {
        var last = await _backupService.GetLastBackupTimeAsync();
        LastBackupText = last.HasValue
            ? $"{Loc.GetString("LabelLastBackup")} {last.Value:dd-MM-yyyy  hh:mm tt}"
            : $"{Loc.GetString("LabelLastBackup")} {Loc.GetString("MsgNoBackupYet")}";
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (!BaqayaFormulaEvaluator.TryValidate(BaqayaFormula, out var err))
        {
            _toast.ShowError($"{Loc.GetString("MsgInvalidFormula")} {err}");
            return;
        }

        var s = await _settingsService.GetSettingsAsync();
        s.BusinessName = string.IsNullOrWhiteSpace(BusinessName) ? "حساب کتاب" : BusinessName.Trim();
        s.LogoPath = LogoPath;
        s.PrimaryCurrencyLabel = string.IsNullOrWhiteSpace(PrimaryCurrencyLabel) ? "درہم" : PrimaryCurrencyLabel.Trim();
        s.SecondaryCurrencyLabel = string.IsNullOrWhiteSpace(SecondaryCurrencyLabel) ? "روپے" : SecondaryCurrencyLabel.Trim();
        s.DefaultExchangeRate = DefaultExchangeRate;
        s.BaqayaFormula = BaqayaFormula.Trim();
        s.PrintFooterNote = PrintFooterNote;
        s.UseUrduNumerals = UseUrduNumerals;
        s.FontPreference = UseNaskhFont ? "Naskh" : "Nastaliq";
        s.ThemeMode = IsDarkTheme ? "Dark" : "Light";
        s.LanguageCode = "ur-PK";
        s.BackupFolderPath = BackupFolderPath;
        s.AutoBackupOnExit = AutoBackupOnExit;
        s.IsPinEnabled = false;

        await _settingsService.SaveSettingsAsync(s);

        Loc.UseUrduNumerals = UseUrduNumerals;
        Loc.SetFont(UseNaskhFont ? AppFont.Naskh : AppFont.Nastaliq);
        Loc.NotifyFormattingChanged();
        _themeService.ApplyTheme(IsDarkTheme ? AppTheme.Dark : AppTheme.Light);

        _toast.ShowSuccess(Loc.GetString("MsgSettingsSaved"));
    }

    [RelayCommand]
    private async Task SaveCredentialsAsync()
    {
        var s = await _settingsService.GetSettingsAsync();

        if (IsPasswordEnabled && string.IsNullOrWhiteSpace(Username))
        {
            _toast.ShowWarning(Loc.GetString("MsgPasswordRequired"));
            return;
        }

        if (!string.IsNullOrWhiteSpace(NewPassword) || !string.IsNullOrWhiteSpace(ConfirmPassword))
        {
            if (NewPassword != ConfirmPassword)
            {
                _toast.ShowError(Loc.GetString("MsgPasswordMismatch"));
                return;
            }

            var (hash, salt) = PinHasher.HashPin(NewPassword.Trim());
            s.PasswordHash = hash;
            s.PasswordSalt = salt;
        }
        else if (IsPasswordEnabled && string.IsNullOrEmpty(s.PasswordHash))
        {
            _toast.ShowWarning(Loc.GetString("MsgPasswordRequired"));
            return;
        }

        s.IsPinEnabled = false;
        s.IsPasswordEnabled = IsPasswordEnabled;
        s.Username = string.IsNullOrWhiteSpace(Username) ? null : Username.Trim();

        await _settingsService.SaveSettingsAsync(s);

        NewPassword = string.Empty;
        ConfirmPassword = string.Empty;
        _toast.ShowSuccess(Loc.GetString("MsgCredentialsUpdated"));
    }

    [RelayCommand]
    private void BrowseLogo()
    {
        var dlg = new OpenFileDialog { Filter = Loc.GetString("FilterImageFiles") };
        if (dlg.ShowDialog() == true)
            LogoPath = dlg.FileName;
    }

    [RelayCommand]
    private void BrowseBackupFolder()
    {
        var dlg = new OpenFolderDialog();
        if (dlg.ShowDialog() == true)
            BackupFolderPath = dlg.FolderName;
    }

    [RelayCommand]
    private async Task BackupNowAsync()
    {
        if (!TryBeginBackupOperation()) return;
        try
        {
        await _backupService.RunDailyExitBackupAsync();
        _toast.ShowSuccess(Loc.GetString("MsgBackupSuccess"));
        }
        finally { EndBackupOperation(); }
    }

    [RelayCommand]
    private async Task RestoreDbAsync()
    {
        if (!TryBeginBackupOperation()) return;
        var dlg = new OpenFileDialog { Filter = Loc.GetString("FilterDbFiles") };
        if (dlg.ShowDialog() != true) { EndBackupOperation(); return; }

        var confirm = MessageBox.Show(
            Loc.GetString("MsgConfirmRestore"),
            Loc.GetString("AppTitle"),
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) { EndBackupOperation(); return; }

        try
        {
            await _backupService.RestoreFromBackupFileAsync(dlg.FileName);
            RestartAfterRestore();
        }
        finally { EndBackupOperation(); }
    }

    [RelayCommand]
    private async Task ExportHkBackupAsync()
    {
        if (!TryBeginBackupOperation()) return;
        var dlg = new SaveFileDialog
        {
            Filter = Loc.GetString("FilterHkBackupFiles"),
            FileName = $"HisaabKitaab_{DateTime.Today:yyyyMMdd}.hkbackup"
        };
        if (dlg.ShowDialog() != true) { EndBackupOperation(); return; }

        try
        {
            await _backupService.ExportPortableBackupAsync(dlg.FileName);
            await RefreshLastBackupTextAsync();
            _toast.ShowSuccess(Loc.GetString("MsgBackupSuccess"));
        }
        finally { EndBackupOperation(); }
    }

    [RelayCommand]
    private async Task ImportHkBackupAsync()
    {
        if (!TryBeginBackupOperation()) return;
        var dlg = new OpenFileDialog { Filter = Loc.GetString("FilterHkBackupFiles") };
        if (dlg.ShowDialog() != true) { EndBackupOperation(); return; }

        var confirm = MessageBox.Show(
            Loc.GetString("MsgConfirmRestore"),
            Loc.GetString("AppTitle"),
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) { EndBackupOperation(); return; }

        try
        {
            await _backupService.ImportPortableBackupAsync(dlg.FileName);
            RestartAfterRestore();
        }
        finally { EndBackupOperation(); }
    }

    [RelayCommand]
    private async Task ExportExcelAsync()
    {
        if (!TryBeginBackupOperation()) return;
        var dlg = new SaveFileDialog
        {
            Filter = Loc.GetString("FilterExcelFiles"),
            FileName = $"HisaabKitaab_{DateTime.Today:yyyyMMdd}.xlsx"
        };
        if (dlg.ShowDialog() != true) { EndBackupOperation(); return; }

        try
        {
            await _excelExport.ExportAllToExcelAsync(dlg.FileName);
            _toast.ShowSuccess(Loc.GetString("MsgExcelSuccess"));
        }
        finally { EndBackupOperation(); }
    }

    [RelayCommand]
    private async Task ConnectGoogleDriveAsync()
    {
        if (IsGoogleDriveBusy) return;
        IsGoogleDriveBusy = true;
        try
        {
            var status = await _googleDriveService.ConnectAsync();
            RefreshGoogleDriveStatus();
            _toast.ShowSuccess($"گوگل ڈرائیو منسلک ہو گیا: {status.ConnectedEmail}");
        }
        catch (Exception ex)
        {
            _toast.ShowError($"گوگل ڈرائیو سائن ان ناکام: {ex.Message}");
        }
        finally
        {
            IsGoogleDriveBusy = false;
        }
    }

    [RelayCommand]
    private async Task DisconnectGoogleDriveAsync()
    {
        if (IsGoogleDriveBusy) return;
        IsGoogleDriveBusy = true;
        try
        {
            await _googleDriveService.DisconnectAsync();
            RefreshGoogleDriveStatus();
            _toast.ShowInfo("گوگل ڈرائیو منقطع کر دیا گیا۔");
        }
        catch (Exception ex)
        {
            _toast.ShowError(ex.Message);
        }
        finally
        {
            IsGoogleDriveBusy = false;
        }
    }

    [RelayCommand]
    private async Task UploadToGoogleDriveAsync()
    {
        if (IsGoogleDriveBusy || !TryBeginBackupOperation()) return;
        IsGoogleDriveBusy = true;
        try
        {
            var fileName = await _googleDriveService.UploadBackupNowAsync();
            RefreshGoogleDriveStatus();
            _toast.ShowSuccess($"کلاؤڈ بیک اپ مکمل ہو گیا: {fileName}");
        }
        catch (Exception ex)
        {
            _toast.ShowError($"گوگل ڈرائیو اپ لوڈ ناکام: {ex.Message}");
        }
        finally
        {
            IsGoogleDriveBusy = false;
            EndBackupOperation();
        }
    }

    [RelayCommand]
    private async Task RestoreFromGoogleDriveAsync()
    {
        if (IsGoogleDriveBusy || !TryBeginBackupOperation()) return;

        var confirm = MessageBox.Show(
            "کیا آپ واقعی Google Drive کے تازہ ترین بیک اپ سے ڈیٹا بحال کرنا چاہتے ہیں؟ موجودہ ڈیٹا تبدیل ہو جائے گا۔",
            Loc.GetString("AppTitle"),
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) { EndBackupOperation(); return; }

        IsGoogleDriveBusy = true;
        try
        {
            await _googleDriveService.RestoreLatestBackupAsync();
            RestartAfterRestore();
        }
        catch (Exception ex)
        {
            _toast.ShowError($"کلاؤڈ بحالی ناکام: {ex.Message}");
        }
        finally
        {
            IsGoogleDriveBusy = false;
            EndBackupOperation();
        }
    }

    private bool TryBeginBackupOperation() =>
        Interlocked.CompareExchange(ref _backupOperationInProgress, 1, 0) == 0;

    private void EndBackupOperation() => Interlocked.Exchange(ref _backupOperationInProgress, 0);

    private void RestartAfterRestore()
    {
        var exePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exePath))
        {
            _toast.ShowError("Restore مکمل ہوگیا ہے۔ براہ کرم ایپ بند کرکے دوبارہ کھولیں۔");
            return;
        }

        Process.Start(new ProcessStartInfo(exePath) { UseShellExecute = true });
        Application.Current.Shutdown(0);
    }
}
