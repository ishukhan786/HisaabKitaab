using HisaabKitaab.Core.Entities;
using HisaabKitaab.Reports.Models;

namespace HisaabKitaab.Reports.Interfaces;

public interface IRoznamchaReportService
{
    byte[] GenerateDailyReportPdf(
        DateTime date,
        decimal openingBalance,
        IReadOnlyList<RoznamchaEntry> entries,
        ReportOptions options,
        decimal? naqdCash = null);

    byte[] GenerateDateRangeReportPdf(
        DateTime from,
        DateTime to,
        decimal openingBalance,
        IReadOnlyList<RoznamchaEntry> entries,
        ReportOptions options);

    IReadOnlyList<byte[]> GenerateDailyPreviewImages(
        DateTime date,
        decimal openingBalance,
        IReadOnlyList<RoznamchaEntry> entries,
        ReportOptions options,
        decimal? naqdCash = null);

    IReadOnlyList<byte[]> GenerateDateRangePreviewImages(
        DateTime from,
        DateTime to,
        decimal openingBalance,
        IReadOnlyList<RoznamchaEntry> entries,
        ReportOptions options);
}
