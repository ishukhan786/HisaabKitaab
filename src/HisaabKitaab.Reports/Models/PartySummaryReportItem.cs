namespace HisaabKitaab.Reports.Models;

public sealed record PartySummaryReportItem(
    string Name,
    string Currency,
    int TotalEntries,
    decimal TotalBaqaya,
    decimal TotalDirham,
    decimal TotalPkr);
