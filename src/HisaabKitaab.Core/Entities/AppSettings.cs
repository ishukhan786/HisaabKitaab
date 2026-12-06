namespace HisaabKitaab.Core.Entities;

/// <summary>
/// Single-row application settings persisted in SQLite.
/// </summary>
public class AppSettings
{
    public int Id { get; set; } = 1;
    public string BusinessName { get; set; } = "حساب کتاب";
    public string? LogoPath { get; set; }
    public string PrimaryCurrencyLabel { get; set; } = "درہم";
    public string SecondaryCurrencyLabel { get; set; } = "روپے";
    public string LanguageCode { get; set; } = "ur-PK";
    public bool UseUrduNumerals { get; set; }
    public string FontPreference { get; set; } = "Nastaliq";
    public string ThemeMode { get; set; } = "Light";
    public string BaqayaFormula { get; set; } = "(Dirham * ExchangeRate) - Pkr";
    public decimal DefaultExchangeRate { get; set; } = 75.00m;
    public string? BackupFolderPath { get; set; }
    public bool AutoBackupOnExit { get; set; } = true;
    public bool IsPinEnabled { get; set; }
    public string? PinHash { get; set; }
    public string? PinSalt { get; set; }
    public bool IsPasswordEnabled { get; set; }
    public string? Username { get; set; }
    public string? PasswordHash { get; set; }
    public string? PasswordSalt { get; set; }
    public string? PrintFooterNote { get; set; }
    public double PrintFontSize { get; set; } = 11.0;
    public double RoznamchaPrintFontSize { get; set; } = 9.0;
}
