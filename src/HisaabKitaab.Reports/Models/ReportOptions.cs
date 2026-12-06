namespace HisaabKitaab.Reports.Models;

public class ReportOptions
{
    public string BusinessName { get; set; } = "حساب کتاب";
    public string? PartyName { get; set; }
    public string? LogoPath { get; set; }
    public bool IsUrdu { get; set; } = true;
    public bool UseUrduNumerals { get; set; }
    public string FontPreference { get; set; } = "Nastaliq";
    public float TableFontSize { get; set; } = 11.0f;
    public string PrimaryCurrencyLabel { get; set; } = "درہم";
    public string SecondaryCurrencyLabel { get; set; } = "روپے";
    public string? PrintFooterNote { get; set; }
    public bool IsLandscape { get; set; } = true;
}
