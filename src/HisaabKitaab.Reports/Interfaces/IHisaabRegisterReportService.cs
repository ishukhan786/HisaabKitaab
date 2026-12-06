using HisaabKitaab.Core.Entities;
using HisaabKitaab.Reports.Models;

namespace HisaabKitaab.Reports.Interfaces;

public interface IHisaabRegisterReportService
{
    byte[] GenerateRegisterLandscapePdf(
        IReadOnlyList<HisaabRegisterEntry> entries,
        DateTime? from,
        DateTime? to,
        ReportOptions options);

    IReadOnlyList<byte[]> GenerateRegisterPreviewImages(
        IReadOnlyList<HisaabRegisterEntry> entries,
        DateTime? from,
        DateTime? to,
        ReportOptions options);

    byte[] GeneratePartiesSummaryPdf(
        IReadOnlyList<PartySummaryReportItem> items,
        string periodLabel,
        ReportOptions options);

    IReadOnlyList<byte[]> GeneratePartiesSummaryPreviewImages(
        IReadOnlyList<PartySummaryReportItem> items,
        string periodLabel,
        ReportOptions options);
}
