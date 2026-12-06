using HisaabKitaab.Core.Entities;
using HisaabKitaab.Core.Enums;

namespace HisaabKitaab.Core.Interfaces;

public interface ISettingsService
{
    Task<AppSettings> GetSettingsAsync(CancellationToken cancellationToken = default);
    Task SaveSettingsAsync(AppSettings settings, CancellationToken cancellationToken = default);
}

public interface ILocalizationService
{
    bool UseUrduNumerals { get; set; }
    AppFont CurrentFont { get; }
    event EventHandler? FormattingChanged;
    void SetFont(AppFont font);
    void NotifyFormattingChanged();
    string GetString(string key);
    string FormatNumber(decimal value, string format = "N0");
    string FormatInt(int value);
    string FormatDate(DateTime date);
}

public interface IThemeService
{
    AppTheme CurrentTheme { get; }
    event EventHandler<AppTheme>? ThemeChanged;
    void ApplyTheme(AppTheme theme);
}

public interface INavigationService
{
    NavigationPage CurrentPage { get; }
    event EventHandler<NavigationPage>? PageChanged;
    void NavigateTo(NavigationPage page);
}

public interface IToastService
{
    void ShowSuccess(string message);
    void ShowError(string message);
    void ShowInfo(string message);
    void ShowWarning(string message);
}

public interface IBackupService
{
    string DatabasePath { get; }
    Task<string> CreatePreMigrationBackupAsync(CancellationToken cancellationToken = default);
    Task RestoreFromBackupFileAsync(string backupFilePath, CancellationToken cancellationToken = default);
    Task RunDailyExitBackupAsync(CancellationToken cancellationToken = default);
    Task ExportPortableBackupAsync(string destinationHkBackupPath, CancellationToken cancellationToken = default);
    Task ImportPortableBackupAsync(string sourceHkBackupPath, CancellationToken cancellationToken = default);
    Task<DateTime?> GetLastBackupTimeAsync(CancellationToken cancellationToken = default);
}

public sealed record GoogleDriveStatus(
    bool HasCredentials,
    bool IsConnected,
    string? ConnectedEmail,
    bool AutoBackupEnabled,
    DateTime? LastCloudBackupLocal);

public sealed record GoogleDriveBackupFile(
    string FileId,
    string Name,
    DateTime? ModifiedTimeLocal,
    long SizeBytes);

public interface IGoogleDriveBackupService
{
    GoogleDriveStatus GetStatus();
    Task ImportCredentialsFileAsync(string jsonFilePath, CancellationToken cancellationToken = default);
    Task<GoogleDriveStatus> ConnectAsync(CancellationToken cancellationToken = default);
    Task DisconnectAsync(CancellationToken cancellationToken = default);
    void SetAutoBackupEnabled(bool enabled);
    Task<string> UploadBackupNowAsync(CancellationToken cancellationToken = default);
    Task TryAutoBackupOnExitAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GoogleDriveBackupFile>> ListBackupsAsync(CancellationToken cancellationToken = default);
    Task RestoreLatestBackupAsync(CancellationToken cancellationToken = default);
    Task RestoreBackupByIdAsync(string fileId, CancellationToken cancellationToken = default);
}
