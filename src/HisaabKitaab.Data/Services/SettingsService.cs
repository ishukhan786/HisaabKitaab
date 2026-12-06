using HisaabKitaab.Core.Entities;
using HisaabKitaab.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HisaabKitaab.Data.Services;

public class SettingsService : ISettingsService
{
    private readonly AppDbContext _context;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private AppSettings? _cachedSettings;

    public SettingsService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<AppSettings> GetSettingsAsync(CancellationToken cancellationToken = default)
    {
        if (_cachedSettings is not null)
            return Clone(_cachedSettings);

        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_cachedSettings is not null)
                return Clone(_cachedSettings);

            var settings = await _context.AppSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == 1, cancellationToken);

            if (settings is null)
            {
                settings = new AppSettings { Id = 1 };
                _context.AppSettings.Add(settings);
                await _context.SaveChangesAsync(cancellationToken);
                _context.Entry(settings).State = EntityState.Detached;
            }

            _cachedSettings = settings;
            return Clone(settings);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task SaveSettingsAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            settings.Id = 1;
            var existing = await _context.AppSettings.FirstOrDefaultAsync(s => s.Id == 1, cancellationToken);
            if (existing is null)
            {
                _context.AppSettings.Add(settings);
            }
            else
            {
                _context.Entry(existing).CurrentValues.SetValues(settings);
            }

            await _context.SaveChangesAsync(cancellationToken);
            _context.ChangeTracker.Clear();
            _cachedSettings = Clone(settings);
        }
        finally
        {
            _lock.Release();
        }
    }

    private static AppSettings Clone(AppSettings s) => new()
    {
        Id = s.Id,
        BusinessName = s.BusinessName,
        LogoPath = s.LogoPath,
        PrimaryCurrencyLabel = s.PrimaryCurrencyLabel,
        SecondaryCurrencyLabel = s.SecondaryCurrencyLabel,
        LanguageCode = s.LanguageCode,
        UseUrduNumerals = s.UseUrduNumerals,
        FontPreference = s.FontPreference,
        ThemeMode = s.ThemeMode,
        BaqayaFormula = s.BaqayaFormula,
        DefaultExchangeRate = s.DefaultExchangeRate,
        BackupFolderPath = s.BackupFolderPath,
        AutoBackupOnExit = s.AutoBackupOnExit,
        IsPinEnabled = s.IsPinEnabled,
        PinHash = s.PinHash,
        PinSalt = s.PinSalt,
        IsPasswordEnabled = s.IsPasswordEnabled,
        Username = s.Username,
        PasswordHash = s.PasswordHash,
        PasswordSalt = s.PasswordSalt,
        PrintFooterNote = s.PrintFooterNote,
        PrintFontSize = s.PrintFontSize,
        RoznamchaPrintFontSize = s.RoznamchaPrintFontSize
    };
}
