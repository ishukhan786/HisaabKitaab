using System.IO.Compression;
using HisaabKitaab.Core.Interfaces;
using Microsoft.Data.Sqlite;

namespace HisaabKitaab.Data.Services;

public class BackupService : IBackupService
{
    private readonly ISettingsService _settingsService;

    public BackupService(ISettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    public string DatabasePath => DatabaseInitializer.GetDatabasePath();

    public async Task<DateTime?> GetLastBackupTimeAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _settingsService.GetSettingsAsync(cancellationToken);
        var folder = string.IsNullOrWhiteSpace(settings.BackupFolderPath)
            ? Path.Combine(DatabaseInitializer.GetDatabaseDirectory(), "Backups")
            : settings.BackupFolderPath;

        if (!Directory.Exists(folder))
            return null;

        var latest = Directory.EnumerateFiles(folder, "*.*")
            .Where(f => f.EndsWith(".db", StringComparison.OrdinalIgnoreCase)
                     || f.EndsWith(".hkbackup", StringComparison.OrdinalIgnoreCase))
            .Select(f => File.GetLastWriteTime(f))
            .OrderByDescending(t => t)
            .FirstOrDefault();

        return latest == default ? null : latest;
    }

    public Task<string> CreatePreMigrationBackupAsync(CancellationToken cancellationToken = default)
    {
        var backupDir = Path.Combine(DatabaseInitializer.GetDatabaseDirectory(), "PreMigrationBackups");
        Directory.CreateDirectory(backupDir);
        var fileName = $"hisaabkitaab_premigration_{DateTime.Now:yyyyMMdd_HHmmss}.db";
        var destPath = Path.Combine(backupDir, fileName);

        CopySqliteSafely(DatabasePath, destPath);
        return Task.FromResult(destPath);
    }

    public Task RestoreFromBackupFileAsync(string backupFilePath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(backupFilePath))
            throw new FileNotFoundException("بیک اپ فائل نہیں ملی۔", backupFilePath);

        var tempPath = Path.Combine(Path.GetTempPath(), $"hk_restore_{Guid.NewGuid():N}.db");
        try
        {
            File.Copy(backupFilePath, tempPath, overwrite: true);
            ValidateDatabaseFile(tempPath);
            ReplaceDatabase(tempPath);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
        return Task.CompletedTask;
    }

    public async Task RunDailyExitBackupAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _settingsService.GetSettingsAsync(cancellationToken);
        if (!settings.AutoBackupOnExit || !File.Exists(DatabasePath))
            return;

        var folder = string.IsNullOrWhiteSpace(settings.BackupFolderPath)
            ? Path.Combine(DatabaseInitializer.GetDatabaseDirectory(), "Backups")
            : settings.BackupFolderPath;

        Directory.CreateDirectory(folder);

        var todayStamp = DateTime.Now.ToString("yyyyMMdd");
        var destPath = Path.Combine(folder, $"HisaabKitaab_{todayStamp}.db");
        CopySqliteSafely(DatabasePath, destPath);

        // Keep last 30 daily backups
        var files = new DirectoryInfo(folder)
            .GetFiles("HisaabKitaab_*.db")
            .OrderByDescending(f => f.CreationTimeUtc)
            .Skip(30);

        foreach (var old in files)
        {
            old.Delete();
        }
    }

    public async Task ExportPortableBackupAsync(string destinationHkBackupPath, CancellationToken cancellationToken = default)
    {
        var tempDb = Path.Combine(Path.GetTempPath(), $"hk_export_{Guid.NewGuid():N}.db");
        try
        {
            CopySqliteSafely(DatabasePath, tempDb);
            if (File.Exists(destinationHkBackupPath))
                File.Delete(destinationHkBackupPath);

            using var archive = ZipFile.Open(destinationHkBackupPath, ZipArchiveMode.Create);
            archive.CreateEntryFromFile(tempDb, "hisaabkitaab.db");
            await Task.CompletedTask;
        }
        finally
        {
            if (File.Exists(tempDb)) File.Delete(tempDb);
        }
    }

    public Task ImportPortableBackupAsync(string sourceHkBackupPath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(sourceHkBackupPath))
            throw new FileNotFoundException("بیک اپ پیکج نہیں ملا۔", sourceHkBackupPath);

        using var archive = ZipFile.OpenRead(sourceHkBackupPath);
        var dbEntry = archive.GetEntry("hisaabkitaab.db")
            ?? throw new InvalidDataException("غلط .hkbackup فائل: hisaabkitaab.db موجود نہیں۔");

        var tempPath = Path.Combine(Path.GetTempPath(), $"hk_import_{Guid.NewGuid():N}.db");
        try
        {
            dbEntry.ExtractToFile(tempPath, overwrite: true);
            ValidateDatabaseFile(tempPath);
            ReplaceDatabase(tempPath);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
        return Task.CompletedTask;
    }

    private void ReplaceDatabase(string sourcePath)
    {
        SqliteConnection.ClearAllPools();
        DeleteWalAndShm(DatabasePath);
        Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath)!);
        File.Copy(sourcePath, DatabasePath, overwrite: true);
        DeleteWalAndShm(DatabasePath);
    }

    private static void ValidateDatabaseFile(string path)
    {
        try
        {
            using var connection = new SqliteConnection($"Data Source={path};Mode=ReadOnly;Pooling=False");
            connection.Open();

            using (var integrity = connection.CreateCommand())
            {
                integrity.CommandText = "PRAGMA integrity_check;";
                if (!string.Equals(integrity.ExecuteScalar()?.ToString(), "ok", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("بیک اپ ڈیٹا بیس خراب ہے۔");
            }

            using var schema = connection.CreateCommand();
            schema.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='AppSettings';";
            if (Convert.ToInt32(schema.ExecuteScalar()) != 1)
                throw new InvalidDataException("یہ HisaabKitaab کا درست ڈیٹا بیس نہیں ہے۔");
        }
        catch (SqliteException ex)
        {
            throw new InvalidDataException("بیک اپ فائل درست SQLite ڈیٹا بیس نہیں ہے۔", ex);
        }
    }

    private static void DeleteWalAndShm(string dbPath)
    {
        var wal = dbPath + "-wal";
        var shm = dbPath + "-shm";
        if (File.Exists(wal)) File.Delete(wal);
        if (File.Exists(shm)) File.Delete(shm);
    }

    private static void CopySqliteSafely(string sourcePath, string destinationPath)
    {
        if (!File.Exists(sourcePath)) return;

        using var source = new SqliteConnection($"Data Source={sourcePath};Pooling=False");
        using var destination = new SqliteConnection($"Data Source={destinationPath};Pooling=False");
        source.Open();
        destination.Open();
        source.BackupDatabase(destination);
    }
}
