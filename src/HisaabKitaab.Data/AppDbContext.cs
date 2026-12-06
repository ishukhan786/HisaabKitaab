using HisaabKitaab.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace HisaabKitaab.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerLedgerEntry> CustomerLedgerEntries => Set<CustomerLedgerEntry>();
    public DbSet<RoznamchaEntry> RoznamchaEntries => Set<RoznamchaEntry>();
    public DbSet<RoznamchaDailySummary> RoznamchaDailySummaries => Set<RoznamchaDailySummary>();
    public DbSet<HisaabParty> HisaabParties => Set<HisaabParty>();
    public DbSet<HisaabRegisterEntry> HisaabRegisterEntries => Set<HisaabRegisterEntry>();
    public DbSet<AccountSequence> AccountSequences => Set<AccountSequence>();
    public DbSet<ChangeLogEntry> ChangeLogs => Set<ChangeLogEntry>();
    public DbSet<AppSettings> AppSettings => Set<AppSettings>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.AccountNumber).IsRequired().HasMaxLength(20);
            entity.HasIndex(e => e.AccountNumber).IsUnique();
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.HasIndex(e => e.Name);
            entity.Property(e => e.Phone).HasMaxLength(50);
            entity.HasIndex(e => e.Phone);
            entity.Property(e => e.Address).HasMaxLength(500);
            entity.Property(e => e.CurrentBalance).HasPrecision(18, 2);
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        modelBuilder.Entity<CustomerLedgerEntry>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Details).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Banam).HasPrecision(18, 2);
            entity.Property(e => e.Jama).HasPrecision(18, 2);
            entity.Property(e => e.Baqaya).HasPrecision(18, 2);
            entity.HasIndex(e => new { e.CustomerId, e.Date, e.SortOrder });
            entity.HasOne(e => e.Customer)
                  .WithMany(c => c.LedgerEntries)
                  .HasForeignKey(e => e.CustomerId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        modelBuilder.Entity<RoznamchaEntry>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Details).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Banam).HasPrecision(18, 2);
            entity.Property(e => e.Jama).HasPrecision(18, 2);
            entity.Property(e => e.Baqaya).HasPrecision(18, 2);
            entity.HasIndex(e => new { e.Date, e.SortOrder });
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        modelBuilder.Entity<RoznamchaDailySummary>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Date).IsUnique();
            entity.Property(e => e.NaqdCash).HasPrecision(18, 2);
        });

        modelBuilder.Entity<HisaabParty>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Currency).IsRequired().HasMaxLength(40);
            entity.HasIndex(e => e.Name);
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        modelBuilder.Entity<HisaabRegisterEntry>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Sender).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Receiver).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Address).HasMaxLength(500);
            entity.Property(e => e.Baqaya).HasPrecision(18, 2);
            entity.Property(e => e.Dirham).HasPrecision(18, 2);
            entity.Property(e => e.Pkr).HasPrecision(18, 2);
            entity.HasIndex(e => e.Date);
            entity.HasIndex(e => e.SerialNo);
            entity.HasIndex(e => e.Sender);
            entity.HasIndex(e => e.Receiver);
            entity.HasOne(e => e.Party)
                  .WithMany(p => p.Entries)
                  .HasForeignKey(e => e.PartyId)
                  .OnDelete(DeleteBehavior.SetNull);
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        modelBuilder.Entity<AccountSequence>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasData(new AccountSequence { Id = 1, LastNumber = 0 });
        });

        modelBuilder.Entity<ChangeLogEntry>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EntityName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Action).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Summary).IsRequired().HasMaxLength(1000);
            entity.HasIndex(e => e.ChangedAt);
        });

        modelBuilder.Entity<AppSettings>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.BusinessName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.PrimaryCurrencyLabel).IsRequired().HasMaxLength(20);
            entity.Property(e => e.SecondaryCurrencyLabel).IsRequired().HasMaxLength(20);
            entity.Property(e => e.LanguageCode).IsRequired().HasMaxLength(16);
            entity.Property(e => e.FontPreference).IsRequired().HasMaxLength(20);
            entity.Property(e => e.ThemeMode).IsRequired().HasMaxLength(16);
            entity.Property(e => e.BaqayaFormula).IsRequired().HasMaxLength(200);
            entity.Property(e => e.DefaultExchangeRate).HasPrecision(18, 4);
            entity.HasData(new AppSettings
            {
                Id = 1,
                BusinessName = "حساب کتاب",
                PrimaryCurrencyLabel = "درہم",
                SecondaryCurrencyLabel = "روپے",
                LanguageCode = "ur-PK",
                UseUrduNumerals = false,
                FontPreference = "Nastaliq",
                ThemeMode = "Light",
                BaqayaFormula = "(Dirham * ExchangeRate) - Pkr",
                DefaultExchangeRate = 75.00m,
                AutoBackupOnExit = true,
                IsPinEnabled = false
            });
        });
    }
}
