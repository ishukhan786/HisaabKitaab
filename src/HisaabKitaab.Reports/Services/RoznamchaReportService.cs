using HisaabKitaab.Core.Entities;
using HisaabKitaab.Reports.Helpers;
using HisaabKitaab.Reports.Interfaces;
using HisaabKitaab.Reports.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace HisaabKitaab.Reports.Services;

public class RoznamchaReportService : IRoznamchaReportService
{
    private const string PrimaryHex = "#0F766E";
    private const string GoldHex = "#D4A017";
    private const string JamaHex = "#15803D";
    private const string BanamHex = "#B91C1C";
    private const string ZebraHex = "#F8FAFC";
    private const string BorderHex = "#CBD5E1";

    public byte[] GenerateDailyReportPdf(
        DateTime date,
        decimal openingBalance,
        IReadOnlyList<RoznamchaEntry> entries,
        ReportOptions options,
        decimal? naqdCash = null)
    {
        return BuildDocument(
            title: "روزنامچہ (یومیہ کیش بک)",
            periodLabel: ReportFormatting.FormatDate(date, options.UseUrduNumerals),
            includeDateColumn: false,
            openingBalance: openingBalance,
            entries: entries,
            options: options,
            naqdCash: naqdCash).GeneratePdf();
    }

    public byte[] GenerateDateRangeReportPdf(
        DateTime from,
        DateTime to,
        decimal openingBalance,
        IReadOnlyList<RoznamchaEntry> entries,
        ReportOptions options)
    {
        return BuildDateRangeDocument(from, openingBalance, entries, options).GeneratePdf();
    }

    public IReadOnlyList<byte[]> GenerateDailyPreviewImages(
        DateTime date,
        decimal openingBalance,
        IReadOnlyList<RoznamchaEntry> entries,
        ReportOptions options,
        decimal? naqdCash = null)
    {
        return BuildDocument(
            title: "روزنامچہ (یومیہ کیش بک)",
            periodLabel: ReportFormatting.FormatDate(date, options.UseUrduNumerals),
            includeDateColumn: false,
            openingBalance: openingBalance,
            entries: entries,
            options: options,
            naqdCash: naqdCash)
            .GenerateImages(new ImageGenerationSettings { ImageFormat = ImageFormat.Png, RasterDpi = 150 }).ToList();
    }

    public IReadOnlyList<byte[]> GenerateDateRangePreviewImages(
        DateTime from,
        DateTime to,
        decimal openingBalance,
        IReadOnlyList<RoznamchaEntry> entries,
        ReportOptions options)
    {
        return BuildDateRangeDocument(from, openingBalance, entries, options)
            .GenerateImages(new ImageGenerationSettings { ImageFormat = ImageFormat.Png, RasterDpi = 150 }).ToList();
    }

    private static Document BuildDateRangeDocument(
        DateTime from,
        decimal openingBalance,
        IReadOnlyList<RoznamchaEntry> entries,
        ReportOptions options)
    {
        ReportFormatting.EnsureLicense();
        var grouped = entries
            .GroupBy(e => e.Date.Date)
            .OrderBy(g => g.Key)
            .ToList();

        return Document.Create(container =>
        {
            if (grouped.Count == 0)
            {
                AddRoznamchaPage(
                    container,
                    ReportFormatting.FormatDate(from.Date, options.UseUrduNumerals),
                    openingBalance,
                    Array.Empty<RoznamchaEntry>(),
                    options,
                    naqdCash: null);
                return;
            }

            var runningOpening = openingBalance;
            foreach (var dayGroup in grouped)
            {
                var dayEntries = dayGroup.ToList();
                AddRoznamchaPage(
                    container,
                    ReportFormatting.FormatDate(dayGroup.Key, options.UseUrduNumerals),
                    runningOpening,
                    dayEntries,
                    options,
                    naqdCash: null);

                runningOpening = dayEntries.Count > 0
                    ? dayEntries[^1].Baqaya
                    : runningOpening;
            }
        });
    }

    private static Document BuildDocument(
        string title,
        string periodLabel,
        bool includeDateColumn,
        decimal openingBalance,
        IReadOnlyList<RoznamchaEntry> entries,
        ReportOptions options,
        decimal? naqdCash = null)
    {
        ReportFormatting.EnsureLicense();
        return Document.Create(container =>
            AddRoznamchaPage(container, periodLabel, openingBalance, entries, options, naqdCash));
    }

    private static void AddRoznamchaPage(
        IDocumentContainer container,
        string periodLabel,
        decimal openingBalance,
        IReadOnlyList<RoznamchaEntry> entries,
        ReportOptions options,
        decimal? naqdCash = null)
    {
        var urduNums = options.UseUrduNumerals;
        var fontFamily = ReportFormatting.GetFontFamily(options.FontPreference);
        var bodyFontSize = Math.Clamp(options.TableFontSize > 0 ? options.TableFontSize : 9f, 6f, 20f);
        var headerFontSize = bodyFontSize + 0.5f;
        var summaryLabelSize = Math.Max(6.5f, bodyFontSize - 0.5f);
        var summaryValueSize = bodyFontSize + 1f;
        var summaryHighlightSize = bodyFontSize + 1.5f;

        var totalBanam = entries.Sum(e => e.Banam);
        var totalJama = entries.Sum(e => e.Jama);
        var closingBalance = entries.Count > 0 ? entries[^1].Baqaya : openingBalance;

        container.Page(page =>
            {
                page.Size(options.IsLandscape ? PageSizes.A4.Landscape() : PageSizes.A4);
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontFamily(fontFamily).FontSize(10).FontColor("#0F172A"));
                page.ContentFromRightToLeft();

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        // Right side (first item in RTL): Date
                        row.RelativeItem().AlignBottom().AlignRight()
                            .Text($"تاریخ: {periodLabel}").FontSize(11).SemiBold().FontColor("#0F172A");

                        // Center: Roznamcha title
                        row.RelativeItem().AlignCenter().Column(center =>
                        {
                            center.Item().AlignCenter().Text("روزنامچہ").FontFamily("Bombay Black Unicode", "Bombay Unicode", "Calibri", "Noto Naskh Arabic").FontSize(20).Bold().FontColor(PrimaryHex);
                        });

                        // Left side (last item in RTL): Opening Balance
                        row.RelativeItem().AlignBottom().AlignLeft()
                            .Text($"ابتدائی بقایا: {ReportFormatting.FormatMoney(openingBalance, urduNums)}")
                            .FontSize(10.5f).SemiBold().FontColor(PrimaryHex);
                    });

                    col.Item().PaddingTop(6).BorderBottom(2).BorderColor(GoldHex);
                });

                page.Content().PaddingVertical(10).Column(col =>
                {
                    col.Item().DefaultTextStyle(x => x.FontFamily("Calibri", "Noto Naskh Arabic")).Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.ConstantColumn(55);
                            cols.RelativeColumn(3);
                            cols.ConstantColumn(85);
                            cols.ConstantColumn(85);
                            cols.ConstantColumn(95);
                        });

                        table.Header(header =>
                        {
                            void HeaderCell(string text)
                            {
                                header.Cell().Background(PrimaryHex).Padding(6)
                                    .Text(text).FontColor("#FFFFFF").Bold().FontSize(headerFontSize);
                            }

                            HeaderCell("نمبر شمار");
                            HeaderCell("تفصیل");
                            HeaderCell("بنام");
                            HeaderCell("جمع");
                            HeaderCell("بقایا");
                        });

                        for (var i = 0; i < entries.Count; i++)
                        {
                            var e = entries[i];
                            var bg = i % 2 == 1 ? ZebraHex : "#FFFFFF";

                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(BorderHex).Padding(5)
                                .Text(ReportFormatting.FormatInt(e.SerialNo, urduNums)).FontSize(bodyFontSize);

                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(BorderHex).Padding(5)
                                .Text(e.Details).FontSize(bodyFontSize);
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(BorderHex).Padding(5)
                                .Text(e.Banam > 0 ? ReportFormatting.FormatMoney(e.Banam, urduNums) : "-")
                                .FontColor(BanamHex).FontSize(bodyFontSize);
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(BorderHex).Padding(5)
                                .Text(e.Jama > 0 ? ReportFormatting.FormatMoney(e.Jama, urduNums) : "-")
                                .FontColor(JamaHex).FontSize(bodyFontSize);
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(BorderHex).Padding(5)
                                .Text(ReportFormatting.FormatMoney(e.Baqaya, urduNums)).Bold().FontSize(bodyFontSize);
                        }

                        table.Cell().ColumnSpan(2).Background("#E2E8F0").Padding(6)
                            .Text("میزان").Bold().FontSize(bodyFontSize);
                        table.Cell().Background("#E2E8F0").Padding(6)
                            .Text(ReportFormatting.FormatMoney(totalBanam, urduNums)).Bold().FontColor(BanamHex).FontSize(bodyFontSize);
                        table.Cell().Background("#E2E8F0").Padding(6)
                            .Text(ReportFormatting.FormatMoney(totalJama, urduNums)).Bold().FontColor(JamaHex).FontSize(bodyFontSize);
                        table.Cell().Background("#E2E8F0").Padding(6)
                            .Text(ReportFormatting.FormatMoney(closingBalance, urduNums)).Bold().FontColor(PrimaryHex).FontSize(bodyFontSize);
                    });

                    col.Item().PaddingTop(12).Column(sumSection =>
                    {
                        sumSection.Item().PaddingBottom(4).Text("روزانہ کیش خلاصہ")
                            .FontFamily("Calibri", "Noto Naskh Arabic")
                            .FontSize(10.5f)
                            .Bold()
                            .FontColor(PrimaryHex);

                        sumSection.Item().Row(summary =>
                        {
                            void AddSummaryCell(RowDescriptor row, string label, string value, string valueColor = "#0F172A", float? valueSize = null)
                            {
                                row.RelativeItem()
                                    .Border(0.75f)
                                    .BorderColor("#CBD5E1")
                                    .Background("#F1F5F9")
                                    .PaddingVertical(6)
                                    .PaddingHorizontal(4)
                                    .AlignCenter()
                                    .Column(c =>
                                    {
                                        c.Item().AlignCenter().Text(label)
                                            .FontFamily("Calibri", "Noto Naskh Arabic")
                                            .FontSize(summaryLabelSize)
                                            .SemiBold()
                                            .FontColor("#475569");
                                        c.Item().PaddingTop(2).AlignCenter().Text(value)
                                            .FontFamily("Calibri", "Noto Naskh Arabic")
                                            .FontSize(valueSize ?? summaryValueSize)
                                            .Bold()
                                            .FontColor(valueColor);
                                    });
                            }

                            AddSummaryCell(summary, "سابقہ کیش", ReportFormatting.FormatMoney(openingBalance, urduNums));
                            AddSummaryCell(summary, "کل بنام", ReportFormatting.FormatMoney(totalBanam, urduNums), BanamHex);
                            AddSummaryCell(summary, "کل جمع", ReportFormatting.FormatMoney(totalJama, urduNums), JamaHex);
                            AddSummaryCell(summary, "متوقع کیش", ReportFormatting.FormatMoney(closingBalance, urduNums), PrimaryHex, summaryHighlightSize);

                            if (naqdCash.HasValue)
                            {
                                var farq = naqdCash.Value - closingBalance;
                                var farqColor = farq > 0 ? JamaHex : (farq < 0 ? BanamHex : "#0F172A");
                                AddSummaryCell(summary, "نقد کیش", ReportFormatting.FormatMoney(naqdCash.Value, urduNums));
                                AddSummaryCell(summary, "فرق", ReportFormatting.FormatMoney(farq, urduNums), farqColor);
                            }
                        });
                    });
                });

                page.Footer().Row(row =>
                {
                    row.RelativeItem().Text(options.PrintFooterNote ?? string.Empty).FontSize(8).FontColor("#64748B");
                    row.RelativeItem().AlignLeft().Text(text =>
                    {
                        text.Span("صفحہ ").FontSize(8.5f);
                        text.CurrentPageNumber().FontSize(8.5f);
                        text.Span(" از ").FontSize(8.5f);
                        text.TotalPages().FontSize(8.5f);
                    });
                });
            });
    }
}
