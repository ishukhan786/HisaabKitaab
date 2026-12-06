using System.Text.Json;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Google.Apis.Util.Store;
using HisaabKitaab.Core.Interfaces;
using DriveFile = Google.Apis.Drive.v3.Data.File;

namespace HisaabKitaab.Data.Services;

public class GoogleDriveBackupService : IGoogleDriveBackupService
{
    private const string AppName = "HisaabKitaab";
    private const string BackupFolderName = "HisaabKitaab Backups";
    private const string CredentialsFileName = "google_drive_credentials.json";
    private const string ConfigFileName = "gdrive_config.json";
    private const int MaxCloudBackupsToKeep = 30;
    private static readonly string[] Scopes = [DriveService.Scope.DriveFile];

    private readonly IBackupService _backupService;

    private sealed class DriveConfigState
    {
        public string? ConnectedEmail { get; set; }
        public bool AutoBackupEnabled { get; set; }
        public DateTime? LastCloudBackupUtc { get; set; }
    }

    public GoogleDriveBackupService(IBackupService backupService)
    {
        _backupService = backupService;
    }

    private static string AppDataDir => DatabaseInitializer.GetDatabaseDirectory();
    private static string UserCredentialsPath => Path.Combine(AppDataDir, CredentialsFileName);
    private static string BundledCredentialsPath => Path.Combine(AppContext.BaseDirectory, CredentialsFileName);
    private static string TokenStoreDir => Path.Combine(AppDataDir, "GoogleDriveTokens");
    private static string ConfigPath => Path.Combine(AppDataDir, ConfigFileName);

    private static string? ResolveCredentialsPath()
    {
        if (File.Exists(UserCredentialsPath)) return UserCredentialsPath;
        if (File.Exists(BundledCredentialsPath)) return BundledCredentialsPath;
        return null;
    }

    private static bool HasStoredToken()
        => Directory.Exists(TokenStoreDir) && Directory.EnumerateFiles(TokenStoreDir).Any();

    public GoogleDriveStatus GetStatus()
    {
        var state = LoadState();
        var hasCreds = ResolveCredentialsPath() is not null;
        var isConnected = hasCreds && HasStoredToken() && !string.IsNullOrWhiteSpace(state.ConnectedEmail);
        return new GoogleDriveStatus(
            HasCredentials: hasCreds,
            IsConnected: isConnected,
            ConnectedEmail: isConnected ? state.ConnectedEmail : null,
            AutoBackupEnabled: isConnected && state.AutoBackupEnabled,
            LastCloudBackupLocal: state.LastCloudBackupUtc?.ToLocalTime());
    }

    public async Task ImportCredentialsFileAsync(string jsonFilePath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(jsonFilePath))
            throw new FileNotFoundException("Google credentials فائل نہیں ملی۔", jsonFilePath);

        var json = await File.ReadAllTextAsync(jsonFilePath, cancellationToken);
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("installed", out _) && !doc.RootElement.TryGetProperty("web", out _))
            throw new InvalidDataException("غلط Google OAuth JSON فائل۔ براہ کرم Google Cloud Console سے Desktop App OAuth JSON ڈاؤن لوڈ کریں۔");

        Directory.CreateDirectory(AppDataDir);
        await File.WriteAllTextAsync(UserCredentialsPath, json, cancellationToken);
    }

    public async Task<GoogleDriveStatus> ConnectAsync(CancellationToken cancellationToken = default)
    {
        var credPath = ResolveCredentialsPath()
            ?? throw new InvalidOperationException("پہلے Google Drive OAuth JSON (credentials) فائل منتخب کریں۔");

        var credential = await AuthorizeAsync(credPath, cancellationToken);
        using var service = CreateDriveService(credential);

        var aboutReq = service.About.Get();
        aboutReq.Fields = "user(emailAddress,displayName)";
        var about = await aboutReq.ExecuteAsync(cancellationToken);

        var email = about.User?.EmailAddress ?? about.User?.DisplayName ?? "Connected";
        var state = LoadState();
        state.ConnectedEmail = email;
        state.AutoBackupEnabled = true;
        SaveState(state);

        return GetStatus();
    }

    public async Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        var credPath = ResolveCredentialsPath();
        if (credPath is not null && HasStoredToken())
        {
            try
            {
                var credential = await AuthorizeAsync(credPath, cancellationToken);
                await credential.RevokeTokenAsync(cancellationToken);
            }
            catch
            {
                // Best-effort revoke; always clear local token store.
            }
        }

        if (Directory.Exists(TokenStoreDir))
        {
            Directory.Delete(TokenStoreDir, recursive: true);
        }

        var state = LoadState();
        state.ConnectedEmail = null;
        state.AutoBackupEnabled = false;
        SaveState(state);
    }

    public void SetAutoBackupEnabled(bool enabled)
    {
        var state = LoadState();
        state.AutoBackupEnabled = enabled;
        SaveState(state);
    }

    public async Task<string> UploadBackupNowAsync(CancellationToken cancellationToken = default)
    {
        var credPath = ResolveCredentialsPath()
            ?? throw new InvalidOperationException("Google Drive credentials موجود نہیں ہیں۔");

        if (!HasStoredToken())
            throw new InvalidOperationException("پہلے اپنا Google Drive اکاؤنٹ منسلک کریں۔");

        var credential = await AuthorizeAsync(credPath, cancellationToken);
        using var service = CreateDriveService(credential);

        var folderId = await EnsureBackupFolderAsync(service, cancellationToken);

        var fileName = $"HisaabKitaab_{DateTime.Now:yyyyMMdd}.hkbackup";
        var tempPath = Path.Combine(Path.GetTempPath(), $"hk_gdrive_{Guid.NewGuid():N}.hkbackup");
        try
        {
            await _backupService.ExportPortableBackupAsync(tempPath, cancellationToken);

            var existingId = await FindFileInFolderAsync(service, folderId, fileName, cancellationToken);
            using var stream = new FileStream(tempPath, FileMode.Open, FileAccess.Read, FileShare.Read);

            if (!string.IsNullOrEmpty(existingId))
            {
                var updateMeta = new DriveFile { Name = fileName };
                var updateReq = service.Files.Update(updateMeta, existingId, stream, "application/zip");
                var progress = await updateReq.UploadAsync(cancellationToken);
                if (progress.Exception is not null)
                    throw progress.Exception;
            }
            else
            {
                var createMeta = new DriveFile
                {
                    Name = fileName,
                    Parents = [folderId]
                };
                var createReq = service.Files.Create(createMeta, stream, "application/zip");
                createReq.Fields = "id,name";
                var progress = await createReq.UploadAsync(cancellationToken);
                if (progress.Exception is not null)
                    throw progress.Exception;
            }

            await CleanupOldCloudBackupsAsync(service, folderId, cancellationToken);

            var state = LoadState();
            state.LastCloudBackupUtc = DateTime.UtcNow;
            SaveState(state);

            return fileName;
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    public async Task TryAutoBackupOnExitAsync(CancellationToken cancellationToken = default)
    {
        var status = GetStatus();
        if (!status.IsConnected || !status.AutoBackupEnabled)
            return;

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(15));

        try
        {
            await UploadBackupNowAsync(timeoutCts.Token);
        }
        catch
        {
            // Never block app exit if offline or Drive is unreachable.
        }
    }

    public async Task<IReadOnlyList<GoogleDriveBackupFile>> ListBackupsAsync(CancellationToken cancellationToken = default)
    {
        var credPath = ResolveCredentialsPath()
            ?? throw new InvalidOperationException("Google Drive credentials موجود نہیں ہیں۔");

        if (!HasStoredToken())
            throw new InvalidOperationException("پہلے اپنا Google Drive اکاؤنٹ منسلک کریں۔");

        var credential = await AuthorizeAsync(credPath, cancellationToken);
        using var service = CreateDriveService(credential);

        var folderId = await FindFolderIdAsync(service, cancellationToken);
        if (string.IsNullOrEmpty(folderId))
            return Array.Empty<GoogleDriveBackupFile>();

        var listReq = service.Files.List();
        listReq.Q = $"'{folderId}' in parents and trashed = false and name contains '.hkbackup'";
        listReq.OrderBy = "modifiedTime desc";
        listReq.PageSize = 50;
        listReq.Fields = "files(id,name,modifiedTimeDateTimeOffset,size)";

        var response = await listReq.ExecuteAsync(cancellationToken);
        if (response.Files is null || response.Files.Count == 0)
            return Array.Empty<GoogleDriveBackupFile>();

        return response.Files
            .Select(f => new GoogleDriveBackupFile(
                FileId: f.Id,
                Name: f.Name,
                ModifiedTimeLocal: f.ModifiedTimeDateTimeOffset?.LocalDateTime,
                SizeBytes: f.Size ?? 0L))
            .ToList();
    }

    public async Task RestoreLatestBackupAsync(CancellationToken cancellationToken = default)
    {
        var files = await ListBackupsAsync(cancellationToken);
        if (files.Count == 0)
            throw new FileNotFoundException("Google Drive پر کوئی بیک اپ فائل موجود نہیں ہے۔");

        await RestoreBackupByIdAsync(files[0].FileId, cancellationToken);
    }

    public async Task RestoreBackupByIdAsync(string fileId, CancellationToken cancellationToken = default)
    {
        var credPath = ResolveCredentialsPath()
            ?? throw new InvalidOperationException("Google Drive credentials موجود نہیں ہیں۔");

        if (!HasStoredToken())
            throw new InvalidOperationException("پہلے اپنا Google Drive اکاؤنٹ منسلک کریں۔");

        var credential = await AuthorizeAsync(credPath, cancellationToken);
        using var service = CreateDriveService(credential);

        var tempPath = Path.Combine(Path.GetTempPath(), $"hk_gdrive_restore_{Guid.NewGuid():N}.hkbackup");
        try
        {
            await using (var fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                var getReq = service.Files.Get(fileId);
                var progress = await getReq.DownloadAsync(fs, cancellationToken);
                if (progress.Exception is not null)
                    throw progress.Exception;
            }

            await _backupService.ImportPortableBackupAsync(tempPath, cancellationToken);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    private static async Task<UserCredential> AuthorizeAsync(string credPath, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(credPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        var secrets = (await GoogleClientSecrets.FromStreamAsync(stream, cancellationToken)).Secrets;
        Directory.CreateDirectory(TokenStoreDir);
        return await GoogleWebAuthorizationBroker.AuthorizeAsync(
            secrets,
            Scopes,
            "user",
            cancellationToken,
            new FileDataStore(TokenStoreDir, fullPath: true));
    }

    private static DriveService CreateDriveService(UserCredential credential)
        => new(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = AppName
        });

    private static async Task<string?> FindFolderIdAsync(DriveService service, CancellationToken cancellationToken)
    {
        var req = service.Files.List();
        req.Q = $"mimeType = 'application/vnd.google-apps.folder' and name = '{BackupFolderName}' and trashed = false";
        req.Fields = "files(id)";
        req.PageSize = 1;
        var res = await req.ExecuteAsync(cancellationToken);
        return res.Files?.FirstOrDefault()?.Id;
    }

    private static async Task<string> EnsureBackupFolderAsync(DriveService service, CancellationToken cancellationToken)
    {
        var existing = await FindFolderIdAsync(service, cancellationToken);
        if (!string.IsNullOrEmpty(existing))
            return existing;

        var meta = new DriveFile
        {
            Name = BackupFolderName,
            MimeType = "application/vnd.google-apps.folder"
        };
        var createReq = service.Files.Create(meta);
        createReq.Fields = "id";
        var created = await createReq.ExecuteAsync(cancellationToken);
        return created.Id;
    }

    private static async Task<string?> FindFileInFolderAsync(
        DriveService service, string folderId, string fileName, CancellationToken cancellationToken)
    {
        var escapedName = fileName.Replace("'", "\\'");
        var req = service.Files.List();
        req.Q = $"'{folderId}' in parents and name = '{escapedName}' and trashed = false";
        req.Fields = "files(id)";
        req.PageSize = 1;
        var res = await req.ExecuteAsync(cancellationToken);
        return res.Files?.FirstOrDefault()?.Id;
    }

    private static async Task CleanupOldCloudBackupsAsync(
        DriveService service, string folderId, CancellationToken cancellationToken)
    {
        var listReq = service.Files.List();
        listReq.Q = $"'{folderId}' in parents and trashed = false and name contains '.hkbackup'";
        listReq.OrderBy = "modifiedTime desc";
        listReq.PageSize = 100;
        listReq.Fields = "files(id)";

        var res = await listReq.ExecuteAsync(cancellationToken);
        if (res.Files is null || res.Files.Count <= MaxCloudBackupsToKeep)
            return;

        foreach (var old in res.Files.Skip(MaxCloudBackupsToKeep))
        {
            try
            {
                await service.Files.Delete(old.Id).ExecuteAsync(cancellationToken);
            }
            catch
            {
                // Ignore individual cleanup errors.
            }
        }
    }

    private static DriveConfigState LoadState()
    {
        try
        {
            if (!File.Exists(ConfigPath))
                return new DriveConfigState();

            var json = File.ReadAllText(ConfigPath);
            return JsonSerializer.Deserialize<DriveConfigState>(json) ?? new DriveConfigState();
        }
        catch
        {
            return new DriveConfigState();
        }
    }

    private static void SaveState(DriveConfigState state)
    {
        Directory.CreateDirectory(AppDataDir);
        var json = JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(ConfigPath, json);
    }
}
