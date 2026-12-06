using HisaabKitaab.Core.Entities;
using HisaabKitaab.Reports.Helpers;
using HisaabKitaab.Reports.Interfaces;
using HisaabKitaab.Reports.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace HisaabKitaab.Reports.Services;

public class HisaabRegisterReportService : IHisaabRegisterReportService
{
    public const int EntriesPerPage = 10;

    private const string PrimaryHex = "#0F766E";
    private const string GoldHex = "#D4A017";
    private const string ZebraHex = "#F8FAFC";
    private const string BorderHex = "#CBD5E1";

    public byte[] GenerateRegisterLandscapePdf(
        IReadOnlyList<HisaabRegisterEntry> entries,
        DateTime? from,
        DateTime? to,
        ReportOptions options)
    {
        return BuildRegisterDocument(entries, from, to, options).GeneratePdf();
    }

    public IReadOnlyList<byte[]> GenerateRegisterPreviewImages(
        IReadOnlyList<HisaabRegisterEntry> entries,
        DateTime? from,
        DateTime? to,
        ReportOptions options)
    {
        var doc = BuildRegisterDocument(entries, from, to, options);
        return doc.GenerateImages(new ImageGenerationSettings
        {
            ImageFormat = ImageFormat.Png,
            RasterDpi = 150
        }).ToList();
    }

    private static Document BuildRegisterDocument(
        IReadOnlyList<HisaabRegisterEntry> entries,
        DateTime? from,
        DateTime? to,
        ReportOptions options)
    {
        ReportFormatting.EnsureLicense();
        var urduNums = options.UseUrduNumerals;
        var fontFamily = ReportFormatting.GetFontFamily(options.FontPreference);

        var grandBaqaya = entries.Sum(e => e.Baqaya);
        var grandDirham = entries.Sum(e => e.Dirham);
        var grandPkr = entries.Sum(e => e.Pkr);
        var maujodaDirham = grandDirham - grandBaqaya;

        var dateRangeText = (from, to) switch
        {
            (not null, not null) when from.Value.Date == to.Value.Date => ReportFormatting.FormatDate(from.Value, urduNums),
            (not null, not null) => $"{ReportFormatting.FormatDate(from.Value, urduNums)} - {ReportFormatting.FormatDate(to.Value, urduNums)}",
            (not null, null) => $"از {ReportFormatting.FormatDate(from.Value, urduNums)}",
            (null, not null) => $"تک {ReportFormatting.FormatDate(to.Value, urduNums)}",
            _ => entries.Count > 0
                ? ReportFormatting.FormatDate(entries[0].Date, urduNums)
                : ReportFormatting.FormatDate(DateTime.Today, urduNums)
        };

        var partyDisplay = string.IsNullOrWhiteSpace(options.PartyName)
            ? options.BusinessName
            : options.PartyName;

        var cellFont = Math.Clamp(options.TableFontSize, 6f, 18f);
        var headerFont = cellFont * 1.10f;
        var totalFont = cellFont * 1.10f;
        var cellPad = Math.Max(2.5f, cellFont * 0.48f);

        var chunks = entries.Count == 0
            ? new List<List<HisaabRegisterEntry>> { new() }
            : entries.Chunk(EntriesPerPage).Select(c => c.ToList()).ToList();

        var doc = Document.Create(container =>
        {
            for (var pageIdx = 0; pageIdx < chunks.Count; pageIdx++)
            {
                var pageEntries = chunks[pageIdx];
                var isLastPage = pageIdx == chunks.Count - 1;
                var pageBaqaya = pageEntries.Sum(e => e.Baqaya);
                var pageDirham = pageEntries.Sum(e => e.Dirham);
                var pagePkr = pageEntries.Sum(e => e.Pkr);

                container.Page(page =>
                {
                    page.Size(options.IsLandscape ? PageSizes.A4.Landscape() : PageSizes.A4.Portrait());
                    page.Margin(20);
                    page.DefaultTextStyle(x => x
                        .FontFamily("Calibri", "Noto Naskh Arabic")
                        .FontSize(9.5f)
                        .FontColor("#0F172A"));
                    page.ContentFromRightToLeft();

                    page.Header().Column(col =>
                    {
                        col.Item().Row(row =>
                        {
                            // Right side (first item in RTL): Party Name
                            row.RelativeItem().AlignBottom().AlignRight().Text($"پارٹی: {partyDisplay}")
                                .FontSize(11).SemiBold().FontColor("#0F172A");

                            // Center: Title + Date below it
                            row.RelativeItem().AlignCenter().Column(center =>
                            {
                                center.Item().AlignCenter().Text("بائی پاس آرڈر لسٹ").FontSize(18).Bold().FontColor(PrimaryHex);
                                center.Item().AlignCenter().Text($"تاریخ: {dateRangeText}").FontSize(10).SemiBold().FontColor("#475569");
                            });

                            // Left side (last item in RTL): Page No
                            row.RelativeItem().AlignBottom().AlignLeft().Text(text =>
                            {
                                text.Span("صفحہ ").FontSize(10).SemiBold().FontColor("#334155");
                                text.CurrentPageNumber().FontSize(10).SemiBold().FontColor(PrimaryHex);
                                text.Span(" از ").FontSize(10).SemiBold().FontColor("#334155");
                                text.TotalPages().FontSize(10).SemiBold().FontColor(PrimaryHex);
                            });
                        });
                        col.Item().PaddingTop(6).BorderBottom(2).BorderColor(GoldHex);
                    });

                    page.Content().PaddingVertical(8).Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            var serialColWidth = Math.Max(options.IsLandscape ? 78f : 68f, headerFont * 7.2f);
                            cols.ConstantColumn(serialColWidth);
                            cols.RelativeColumn(1.2f);
                            cols.RelativeColumn(2.1f);
                            cols.RelativeColumn(1.2f);
                            cols.ConstantColumn(options.IsLandscape ? 85 : 68);
                            cols.ConstantColumn(options.IsLandscape ? 85 : 68);
                            cols.ConstantColumn(options.IsLandscape ? 90 : 72);
                        });

                        table.Header(header =>
                        {
                            void HeaderCell(string text)
                            {
                                header.Cell()
                                    .Background("#E6F4F1")
                                    .BorderBottom(1.5f)
                                    .BorderColor(PrimaryHex)
                                    .MinHeight(1.5f, Unit.Centimetre)
                                    .PaddingHorizontal(cellPad)
                                    .AlignMiddle()
                                    .Text(text).FontColor("#0F172A").Bold().FontSize(headerFont);
                            }

                            HeaderCell("نمبر شمار");
                            HeaderCell("بھیجنے والا");
                            HeaderCell("وصول کنندہ");
                            HeaderCell("پتہ");
                            var amountHeader = string.IsNullOrWhiteSpace(options.SecondaryCurrencyLabel)
                                || string.Equals(options.SecondaryCurrencyLabel.Trim(), "PKR", StringComparison.OrdinalIgnoreCase)
                                ? "روپیہ"
                                : options.SecondaryCurrencyLabel;

                            HeaderCell("بقایا");
                            HeaderCell("درہم");
                            HeaderCell(amountHeader);
                        });

                        IContainer EntryCell(string bg) => table.Cell()
                            .Background(bg)
                            .BorderTop(0.5f)
                            .BorderBottom(0.5f)
                            .BorderColor("#000000")
                            .MinHeight(1.2f, Unit.Centimetre)
                            .PaddingHorizontal(cellPad)
                            .AlignMiddle();

                        for (var i = 0; i < pageEntries.Count; i++)
                        {
                            var bg = i % 2 == 1 ? ZebraHex : "#FFFFFF";
                            var e = pageEntries[i];
                            EntryCell(bg).Text(ReportFormatting.FormatInt(e.SerialNo, urduNums)).Bold().FontSize(cellFont);
                            EntryCell(bg).Text(e.Sender).Bold().FontSize(cellFont);
                            EntryCell(bg).Text(e.Receiver).Bold().FontSize(cellFont);
                            EntryCell(bg).Text(e.Address).Bold().FontSize(cellFont);
                            if (!string.IsNullOrWhiteSpace(e.BaqayaNote))
                            {
                                EntryCell(bg).Column(col =>
                                {
                                    col.Item().Text(e.BaqayaNote).SemiBold().FontSize(Math.Max(6f, cellFont * 0.72f)).FontColor("#475569");
                                    col.Item().Text(ReportFormatting.FormatMoney(e.Baqaya, urduNums)).Bold().FontSize(cellFont);
                                });
                            }
                            else
                            {
                                EntryCell(bg).Text(ReportFormatting.FormatMoney(e.Baqaya, urduNums)).Bold().FontSize(cellFont);
                            }
                            EntryCell(bg).Text(ReportFormatting.FormatMoney(e.Dirham, urduNums)).Bold().FontSize(cellFont);
                            EntryCell(bg).Text(ReportFormatting.FormatMoney(e.Pkr, urduNums)).Bold().FontSize(cellFont);
                        }

                        if (chunks.Count > 1)
                        {
                            IContainer PageTotalCell(uint colSpan = 1)
                            {
                                var c = colSpan > 1 ? table.Cell().ColumnSpan(colSpan) : table.Cell();
                                return c.Background("#F1F5F9")
                                    .MinHeight(1.2f, Unit.Centimetre)
                                    .PaddingHorizontal(cellPad)
                                    .AlignMiddle();
                            }

                            PageTotalCell(4).Text("صفحہ کا میزان").Bold().FontSize(headerFont);
                            PageTotalCell().Text(ReportFormatting.FormatMoney(pageBaqaya, urduNums)).Bold().FontSize(headerFont);
                            PageTotalCell().Text(ReportFormatting.FormatMoney(pageDirham, urduNums)).Bold().FontSize(headerFont);
                            PageTotalCell().Text(ReportFormatting.FormatMoney(pagePkr, urduNums)).Bold().FontSize(headerFont);
                        }

                        if (isLastPage)
                        {
                            IContainer GrandTotalCell(uint colSpan = 1)
                            {
                                var c = colSpan > 1 ? table.Cell().ColumnSpan(colSpan) : table.Cell();
                                return c.Background("#E6F4F1")
                                    .BorderTop(1.5f)
                                    .BorderColor(PrimaryHex)
                                    .MinHeight(1.5f, Unit.Centimetre)
                                    .PaddingHorizontal(cellPad + 1f)
                                    .AlignMiddle();
                            }

                            GrandTotalCell(4).Row(r =>
                            {
                                r.AutoItem().AlignMiddle().Text("کل میزان").Bold().FontColor("#0F172A").FontSize(totalFont);
                                r.RelativeItem().AlignCenter().AlignMiddle()
                                    .Text($"کل اندراجات: {ReportFormatting.FormatInt(entries.Count, urduNums)}")
                                    .SemiBold().FontColor("#334155").FontSize(totalFont * 0.92f);
                                r.RelativeItem().AlignCenter().AlignMiddle()
                                    .Text($"موجودہ درہم: {ReportFormatting.FormatMoney(maujodaDirham, urduNums)}")
                                    .Bold().FontColor(PrimaryHex).FontSize(totalFont * 0.95f);
                            });
                            GrandTotalCell().Text(ReportFormatting.FormatMoney(grandBaqaya, urduNums)).Bold().FontColor(PrimaryHex).FontSize(totalFont);
                            GrandTotalCell().Text(ReportFormatting.FormatMoney(grandDirham, urduNums)).Bold().FontColor("#0F172A").FontSize(totalFont);
                            GrandTotalCell().Text($"({ReportFormatting.FormatMoney(grandPkr, urduNums)})").Bold().FontColor("#0F172A").FontSize(totalFont);
                        }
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
        });

        return doc;
    }

    public byte[] GeneratePartiesSummaryPdf(
        IReadOnlyList<PartySummaryReportItem> items,
        string periodLabel,
        ReportOptions options)
    {
        return BuildPartiesSummaryDocument(items, periodLabel, options).GeneratePdf();
    }

    public IReadOnlyList<byte[]> GeneratePartiesSummaryPreviewImages(
        IReadOnlyList<PartySummaryReportItem> items,
        string periodLabel,
        ReportOptions options)
    {
        return BuildPartiesSummaryDocument(items, periodLabel, options)
            .GenerateImages(new ImageGenerationSettings { ImageFormat = ImageFormat.Png, RasterDpi = 150 })
            .ToList();
    }

    private static Document BuildPartiesSummaryDocument(
        IReadOnlyList<PartySummaryReportItem> items,
        string periodLabel,
        ReportOptions options)
    {
        ReportFormatting.EnsureLicense();
        var urduNums = options.UseUrduNumerals;
        var now = DateTime.Now;
        var timeText = urduNums
            ? ReportFormatting.FormatInt(now.Hour, true) + ":" + now.Minute.ToString("D2")
            : now.ToString("hh:mm tt");

        var totalEntries = items.Sum(i => i.TotalEntries);
        var totalBaqaya = items.Sum(i => i.TotalBaqaya);
        var totalDirham = items.Sum(i => i.TotalDirham);
        var totalPkr = items.Sum(i => i.TotalPkr);

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(options.IsLandscape ? PageSizes.A4.Landscape() : PageSizes.A4.Portrait());
                page.Margin(24);
                page.DefaultTextStyle(x => x
                    .FontFamily("Calibri", "Noto Naskh Arabic")
                    .FontSize(10f)
                    .FontColor("#0F172A"));
                page.ContentFromRightToLeft();

                page.Header().Column(col =>
                {
                    col.Item().AlignCenter().Text(options.BusinessName).FontSize(18).Bold().FontColor(PrimaryHex);
                    col.Item().AlignCenter().Text("پارٹی خلاصہ رپورٹ").FontSize(12.5f).SemiBold().FontColor("#334155");
                    col.Item().PaddingTop(4).Row(meta =>
                    {
                        meta.RelativeItem().AlignRight().Text($"مدت: {periodLabel}").FontSize(9.5f).SemiBold().FontColor("#475569");
                        meta.RelativeItem().AlignLeft().Text($"پرنٹ تاریخ و وقت: {ReportFormatting.FormatDate(now, urduNums)}   •   {timeText}")
                            .FontSize(9).SemiBold().FontColor("#475569");
                    });
                    col.Item().PaddingTop(6).BorderBottom(2).BorderColor(GoldHex);
                });

                page.Content().PaddingVertical(10).Table(table =>
                {
                    table.ColumnsDefinition(cols =>
                    {
                        cols.ConstantColumn(55);
                        cols.RelativeColumn(2f);
                        cols.ConstantColumn(68);
                        cols.ConstantColumn(75);
                        cols.ConstantColumn(95);
                        cols.ConstantColumn(95);
                        cols.ConstantColumn(100);
                    });

                    table.Header(header =>
                    {
                        void HeaderCell(string text)
                        {
                            header.Cell()
                                .Background("#E6F4F1")
                                .BorderBottom(1.5f)
                                .BorderColor(PrimaryHex)
                                .MinHeight(1.0f, Unit.Centimetre)
                                .PaddingHorizontal(6)
                                .AlignMiddle()
                                .Text(text).FontColor("#0F172A").Bold().FontSize(10f);
                        }

                        HeaderCell("نمبر شمار");
                        HeaderCell("پارٹی کا نام");
                        HeaderCell("کرنسی");
                        HeaderCell("کل اندراجات");
                        HeaderCell("کل بقایا");
                        HeaderCell("کل درہم");
                        HeaderCell("کل روپیہ");
                    });

                    IContainer RowCell(string bg) => table.Cell()
                        .Background(bg)
                        .BorderBottom(0.5f)
                        .BorderColor(BorderHex)
                        .MinHeight(0.85f, Unit.Centimetre)
                        .PaddingHorizontal(6)
                        .AlignMiddle();

                    for (var i = 0; i < items.Count; i++)
                    {
                        var item = items[i];
                        var bg = i % 2 == 1 ? ZebraHex : "#FFFFFF";
                        RowCell(bg).Text(ReportFormatting.FormatInt(i + 1, urduNums)).FontSize(9.5f);
                        RowCell(bg).Text(item.Name).Bold().FontSize(9.5f);
                        RowCell(bg).Text(item.Currency).FontSize(9f).FontColor("#475569");
                        RowCell(bg).Text(ReportFormatting.FormatInt(item.TotalEntries, urduNums)).FontSize(9.5f);
                        RowCell(bg).Text(ReportFormatting.FormatMoney(item.TotalBaqaya, urduNums)).Bold().FontColor(PrimaryHex).FontSize(9.5f);
                        RowCell(bg).Text(ReportFormatting.FormatMoney(item.TotalDirham, urduNums)).FontSize(9.5f);
                        RowCell(bg).Text(ReportFormatting.FormatMoney(item.TotalPkr, urduNums)).FontSize(9.5f);
                    }

                    IContainer TotalCell(uint colSpan = 1)
                    {
                        var c = colSpan > 1 ? table.Cell().ColumnSpan(colSpan) : table.Cell();
                        return c.Background("#E6F4F1")
                            .BorderTop(1.5f)
                            .BorderColor(PrimaryHex)
                            .MinHeight(1.0f, Unit.Centimetre)
                            .PaddingHorizontal(6)
                            .AlignMiddle();
                    }

                    TotalCell(3).Text("کل میزان").Bold().FontSize(10.5f).FontColor("#0F172A");
                    TotalCell().Text(ReportFormatting.FormatInt(totalEntries, urduNums)).Bold().FontSize(10f);
                    TotalCell().Text(ReportFormatting.FormatMoney(totalBaqaya, urduNums)).Bold().FontSize(10f).FontColor(PrimaryHex);
                    TotalCell().Text(ReportFormatting.FormatMoney(totalDirham, urduNums)).Bold().FontSize(10f);
                    TotalCell().Text(ReportFormatting.FormatMoney(totalPkr, urduNums)).Bold().FontSize(10f);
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
        });
    }
}
