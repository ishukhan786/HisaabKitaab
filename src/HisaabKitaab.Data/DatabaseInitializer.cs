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
            await db.Database.ExecuteSqlRawAsync("PRAGMA cache_size=-64000;", cancellationToken);
            await db.Database.ExecuteSqlRawAsync("PRAGMA mmap_size=268435456;", cancellationToken);
            await db.Database.ExecuteSqlRawAsync("PRAGMA busy_timeout=5000;", cancellationToken);

            // Composite & covering indexes engineered for 1,000,000+ entries
            await db.Database.ExecuteSqlRawAsync(
                "CREATE INDEX IF NOT EXISTS IX_HisaabRegisterEntries_IsDeleted_PartyId_Date_SerialNo ON HisaabRegisterEntries (IsDeleted, PartyId, Date, SerialNo, Id);",
                cancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                "CREATE INDEX IF NOT EXISTS IX_HisaabRegisterEntries_Cover_PartySerial ON HisaabRegisterEntries (IsDeleted, PartyId, SerialNo, Id);",
                cancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                "CREATE INDEX IF NOT EXISTS IX_HisaabRegisterEntries_Cover_PartySummary ON HisaabRegisterEntries (IsDeleted, PartyId, Date, Baqaya, Dirham, Pkr);",
                cancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                "CREATE INDEX IF NOT EXISTS IX_HisaabRegisterEntries_Cover_DateParty ON HisaabRegisterEntries (IsDeleted, Date, PartyId, Baqaya, Dirham, Pkr);",
                cancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                "CREATE INDEX IF NOT EXISTS IX_RoznamchaEntries_Cover_OpeningBalance ON RoznamchaEntries (IsDeleted, Date, SortOrder, Id, Baqaya);",
                cancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                "CREATE INDEX IF NOT EXISTS IX_CustomerLedgerEntries_Cover_CustomerBalance ON CustomerLedgerEntries (IsDeleted, CustomerId, Date, SortOrder, Id, Baqaya);",
                cancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                "CREATE INDEX IF NOT EXISTS IX_HisaabRegisterEntries_IsDeleted_Address ON HisaabRegisterEntries (IsDeleted, Address);",
                cancellationToken);
            await db.Database.ExecuteSqlRawAsync("PRAGMA optimize;", cancellationToken);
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

    public static async Task OptimizeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        try
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.ExecuteSqlRawAsync("PRAGMA optimize;", cancellationToken);
        }
        catch
        {
            // Non-fatal maintenance hook on shutdown.
        }
    }
}
