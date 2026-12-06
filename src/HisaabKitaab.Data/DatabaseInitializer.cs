using HisaabKitaab.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HisaabKitaab.Data;

/// <summary>
/// Handles safe SQLite initialization, pre-migration backup, EF Core migrations, and WAL mode.
/// </summary>
public static class DatabaseInitializer
{
    public static string GetDatabaseDirectory()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var dir = Path.Combine(appData, "HisaabKitaab");
        Directory.CreateDirectory(dir);
        return dir;
    }

    public static string GetDatabasePath() => Path.Combine(GetDatabaseDirectory(), "hisaabkitaab.db");

    public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var backupService = scope.ServiceProvider.GetRequiredService<IBackupService>();

        var dbPath = GetDatabasePath();
        var pendingMigrations = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();

        string? preMigrationBackup = null;
        if (File.Exists(dbPath) && pendingMigrations.Count > 0)
        {
            preMigrationBackup = await backupService.CreatePreMigrationBackupAsync(cancellationToken);
        }

        try
        {
            if (pendingMigrations.Count > 0)
            {
                await db.Database.MigrateAsync(cancellationToken);
            }
            else
            {
                await db.Database.EnsureCreatedAsync(cancellationToken);
            }

            await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", cancellationToken);
            await db.Database.ExecuteSqlRawAsync("PRAGMA synchronous=NORMAL;", cancellationToken);
            await db.Database.ExecuteSqlRawAsync("PRAGMA temp_store=MEMORY;", cancellationToken);
            await db.Database.ExecuteSqlRawAsync("PRAGMA cache_size=-16000;", cancellationToken);
            await db.Database.ExecuteSqlRawAsync("PRAGMA mmap_size=67108864;", cancellationToken);

            // Composite indexes for fast queries at 100,000+ entries
            await db.Database.ExecuteSqlRawAsync(
                "CREATE INDEX IF NOT EXISTS IX_HisaabRegisterEntries_IsDeleted_PartyId_Date_SerialNo ON HisaabRegisterEntries (IsDeleted, PartyId, Date, SerialNo, Id);",
                cancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                "CREATE INDEX IF NOT EXISTS IX_HisaabRegisterEntries_IsDeleted_Date_PartyId ON HisaabRegisterEntries (IsDeleted, Date, PartyId);",
                cancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                "CREATE INDEX IF NOT EXISTS IX_RoznamchaEntries_IsDeleted_Date_SortOrder ON RoznamchaEntries (IsDeleted, Date, SortOrder, Id);",
                cancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                "CREATE INDEX IF NOT EXISTS IX_CustomerLedgerEntries_IsDeleted_CustomerId_Date ON CustomerLedgerEntries (IsDeleted, CustomerId, Date, SortOrder, Id);",
                cancellationToken);
        }
        catch (Exception ex)
        {
            if (!string.IsNullOrEmpty(preMigrationBackup) && File.Exists(preMigrationBackup))
            {
                await backupService.RestoreFromBackupFileAsync(preMigrationBackup, cancellationToken);
            }

            throw new InvalidOperationException(
                "ڈیٹا بیس اپ ڈیٹ ناکام ہوگیا۔ پرانا بیک اپ محفوظ طریقے سے بحال کر دیا گیا ہے۔", ex);
        }
    }
}
