using HisaabKitaab.Core.Entities;
using HisaabKitaab.Reports.Helpers;
using HisaabKitaab.Reports.Interfaces;
using HisaabKitaab.Reports.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace HisaabKitaab.Reports.Services;

public class CustomerReportService : ICustomerReportService
{
    private const string PrimaryHex = "#0F766E";
    private const string GoldHex = "#D4A017";
    private const string JamaHex = "#15803D";
    private const string BanamHex = "#B91C1C";
    private const string ZebraHex = "#F8FAFC";
    private const string BorderHex = "#CBD5E1";

    public byte[] GenerateCustomerStatementPdf(
        Customer customer,
        IReadOnlyList<CustomerLedgerEntry> entries,
        DateTime? from,
        DateTime? to,
        ReportOptions options,
        decimal openingBalance = 0m)
    {
        return BuildCustomerStatementDocument(customer, entries, from, to, options, openingBalance).GeneratePdf();
    }

    public IReadOnlyList<byte[]> GenerateCustomerStatementPreviewImages(
        Customer customer,
        IReadOnlyList<CustomerLedgerEntry> entries,
        DateTime? from,
        DateTime? to,
        ReportOptions options,
        decimal openingBalance = 0m)
    {
        return BuildCustomerStatementDocument(customer, entries, from, to, options, openingBalance)
            .GenerateImages(new ImageGenerationSettings { ImageFormat = ImageFormat.Png, RasterDpi = 150 }).ToList();
    }

    private static Document BuildCustomerStatementDocument(
        Customer customer,
        IReadOnlyList<CustomerLedgerEntry> entries,
        DateTime? from,
        DateTime? to,
        ReportOptions options,
        decimal openingBalance = 0m)
    {
        ReportFormatting.EnsureLicense();
        var urduNums = options.UseUrduNumerals;

        var totalBanam = entries.Sum(e => e.Banam);
        var totalJama = entries.Sum(e => e.Jama);
        var netBalance = entries.Count > 0
            ? entries[^1].Baqaya
            : (from.HasValue || to.HasValue ? openingBalance : customer.CurrentBalance);

        var entriesPerPage = options.IsLandscape ? 11 : 18;
        var chunks = entries.Count == 0
            ? new List<List<CustomerLedgerEntry>> { new() }
            : entries.Chunk(entriesPerPage).Select(c => c.ToList()).ToList();

        var dateRangeText = (from, to) switch
        {
            (not null, not null) => $"{ReportFormatting.FormatDate(from.Value, urduNums)} - {ReportFormatting.FormatDate(to.Value, urduNums)}",
            (not null, null) => $"از {ReportFormatting.FormatDate(from.Value, urduNums)}",
            (null, not null) => $"تک {ReportFormatting.FormatDate(to.Value, urduNums)}",
            _ => "مکمل کھاتہ"
        };

        var doc = Document.Create(container =>
        {
            var runningPageOpening = openingBalance;
            for (var pageIdx = 0; pageIdx < chunks.Count; pageIdx++)
            {
                var pageEntries = chunks[pageIdx];
                var pageOpening = runningPageOpening;
                var isFirstPage = pageIdx == 0;
                var isLastPage = pageIdx == chunks.Count - 1;
                var showOpeningRow = !isFirstPage || from.HasValue || openingBalance != 0m;
                var pageClosing = pageEntries.Count > 0 ? pageEntries[^1].Baqaya : pageOpening;
                runningPageOpening = pageClosing;

                container.Page(page =>
                {
                    page.Size(options.IsLandscape ? PageSizes.A4.Landscape() : PageSizes.A4);
                    page.Margin(24);
                    page.DefaultTextStyle(x => x.FontFamily("Calibri", "Noto Naskh Arabic").FontSize(10).FontColor("#0F172A"));
                    page.ContentFromRightToLeft();

                    page.Header().Column(col =>
                    {
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().AlignMiddle().Column(right =>
                            {
                                right.Item().Text(options.BusinessName).FontSize(19).Bold().FontColor(PrimaryHex);
                                right.Item().Text("کسٹمر کھاتہ اسٹیٹمنٹ").FontSize(11.5f).SemiBold().FontColor("#475569");
                            });

                            row.ConstantItem(175).AlignLeft().AlignMiddle().Column(left =>
                            {
                                left.Item().AlignLeft().Text($"مدت: {dateRangeText}").FontSize(9).SemiBold().FontColor("#334155");
                                left.Item().AlignLeft().PaddingTop(2).Text($"تاریخ: {ReportFormatting.FormatDate(DateTime.Today, urduNums)}").FontSize(8.5f).FontColor("#64748B");
                            });
                        });

                        col.Item().PaddingTop(8).BorderBottom(2).BorderColor(GoldHex);

                        col.Item().PaddingTop(8).Background("#F8FAFC").Border(0.75f).BorderColor(BorderHex).Padding(10).Column(infoCol =>
                        {
                            infoCol.Item().Row(topInfo =>
                            {
                                topInfo.RelativeItem().AlignMiddle().Text(t =>
                                {
                                    t.Span("نام: ").SemiBold().FontSize(9.5f).FontColor("#475569");
                                    t.Span(customer.Name).Bold().FontSize(11f).FontColor("#0F172A");
                                });

                                topInfo.RelativeItem().AlignMiddle().Text(t =>
                                {
                                    t.Span("اکاؤنٹ نمبر: ").SemiBold().FontSize(9.5f).FontColor("#475569");
                                    t.Span(customer.AccountNumber).Bold().FontSize(10.5f).FontColor("#0F172A");
                                });
                            });

                            infoCol.Item().PaddingTop(6).Row(bottomInfo =>
                            {
                                bottomInfo.RelativeItem().AlignMiddle().Text(t =>
                                {
                                    t.Span("موبائل نمبر: ").SemiBold().FontSize(9.5f).FontColor("#475569");
                                    t.Span(string.IsNullOrWhiteSpace(customer.Phone) ? "-" : customer.Phone).SemiBold().FontSize(9.5f).FontColor("#0F172A");
                                });

                                bottomInfo.RelativeItem().AlignMiddle().Text(t =>
                                {
                                    t.Span("پتہ: ").SemiBold().FontSize(9.5f).FontColor("#475569");
                                    t.Span(string.IsNullOrWhiteSpace(customer.Address) ? "-" : customer.Address).SemiBold().FontSize(9.5f).FontColor("#0F172A");
                                });
                            });
                        });
                    });

                    page.Content().PaddingVertical(10).Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.ConstantColumn(74);
                            cols.RelativeColumn(3);
                            cols.ConstantColumn(80);
                            cols.ConstantColumn(80);
                            cols.ConstantColumn(116);
                        });

                        table.Header(header =>
                        {
                            void HeaderCell(string text, bool alignCenter = false)
                            {
                                var c = header.Cell()
                                    .Background(PrimaryHex)
                                    .BorderBottom(2)
                                    .BorderColor(GoldHex)
                                    .PaddingVertical(8)
                                    .PaddingHorizontal(7)
                                    .AlignMiddle();
                                var t = alignCenter ? c.AlignCenter().Text(text) : c.AlignRight().Text(text);
                                t.FontColor("#FFFFFF").Bold().FontSize(9.5f);
                            }

                            HeaderCell("تاریخ");
                            HeaderCell("تفصیل");
                            HeaderCell("بنام");
                            HeaderCell("جمع");
                            HeaderCell("بقایا");
                        });

                        void RenderBaqayaCell(IContainer cell, decimal baqaya, bool isTotalRow = false)
                        {
                            var amountText = ReportFormatting.FormatMoney(Math.Abs(baqaya), urduNums);
                            var label = baqaya > 0 ? "بنام" : baqaya < 0 ? "جمع" : string.Empty;
                            var amountColor = baqaya > 0 ? BanamHex : baqaya < 0 ? JamaHex : "#000000";

                            cell.AlignMiddle().Row(r =>
                            {
                                r.RelativeItem().AlignRight().AlignMiddle()
                                    .Text(amountText)
                                    .Bold()
                                    .FontSize(isTotalRow ? 9.5f : 9f)
                                    .FontColor(amountColor);

                                if (!string.IsNullOrEmpty(label))
                                {
                                    r.ConstantItem(34).PaddingRight(4).AlignMiddle()
                                        .PaddingVertical(2).PaddingHorizontal(4).AlignCenter()
                                        .Text(label)
                                        .SemiBold()
                                        .FontSize(8f)
                                        .FontColor("#000000");
                                }
                            });
                        }

                        if (showOpeningRow)
                        {
                            IContainer OpeningCell() => table.Cell()
                                .Background("#F0FDFA")
                                .BorderBottom(1)
                                .BorderColor(PrimaryHex)
                                .MinHeight(24)
                                .PaddingVertical(5)
                                .PaddingHorizontal(7)
                                .AlignMiddle();

                            var openingDateText = isFirstPage && from.HasValue
                                ? ReportFormatting.FormatDate(from.Value, urduNums)
                                : "-";
                            var openingLabel = isFirstPage ? "ابتدائی بقایا" : "گزشتہ صفحہ سے بقایا";

                            OpeningCell().AlignRight().Text(openingDateText).FontSize(9).FontColor("#475569");
                            OpeningCell().AlignRight().Text(openingLabel).Bold().FontSize(9.5f).FontColor(PrimaryHex);
                            OpeningCell().AlignRight().Text("-").FontSize(9).FontColor("#94A3B8");
                            OpeningCell().AlignRight().Text("-").FontSize(9).FontColor("#94A3B8");
                            RenderBaqayaCell(OpeningCell(), pageOpening);
                        }

                        for (var i = 0; i < pageEntries.Count; i++)
                        {
                            var e = pageEntries[i];
                            var bg = i % 2 == 1 ? ZebraHex : "#FFFFFF";

                            IContainer RowCell() => table.Cell()
                                .Background(bg)
                                .BorderBottom(0.5f)
                                .BorderColor("#E2E8F0")
                                .MinHeight(24)
                                .PaddingVertical(5)
                                .PaddingHorizontal(7)
                                .AlignMiddle();

                            RowCell().AlignRight().Text(ReportFormatting.FormatDate(e.Date, urduNums)).FontSize(9).FontColor("#000000");
                            RowCell().AlignRight().Text(e.Details).FontSize(9).FontColor("#000000");
                            RowCell().AlignRight().Text(e.Banam > 0 ? ReportFormatting.FormatMoney(e.Banam, urduNums) : "-")
                                .FontColor("#000000").FontSize(9);
                            RowCell().AlignRight().Text(e.Jama > 0 ? ReportFormatting.FormatMoney(e.Jama, urduNums) : "-")
                                .FontColor("#000000").FontSize(9);
                            RenderBaqayaCell(RowCell(), e.Baqaya);
                        }

                        if (isLastPage)
                        {
                            IContainer TotalCell(uint colSpan = 1)
                            {
                                var c = colSpan > 1 ? table.Cell().ColumnSpan(colSpan) : table.Cell();
                                return c.Background("#E6F4F1")
                                    .BorderTop(1.5f)
                                    .BorderColor(PrimaryHex)
                                    .MinHeight(28)
                                    .PaddingVertical(6)
                                    .PaddingHorizontal(7)
                                    .AlignMiddle();
                            }

                            TotalCell(2).AlignRight().Text("میزان").Bold().FontSize(10).FontColor("#0F172A");
                            TotalCell().AlignRight().Text(ReportFormatting.FormatMoney(totalBanam, urduNums)).Bold().FontSize(9.5f).FontColor(BanamHex);
                            TotalCell().AlignRight().Text(ReportFormatting.FormatMoney(totalJama, urduNums)).Bold().FontSize(9.5f).FontColor(JamaHex);
                            RenderBaqayaCell(TotalCell(), netBalance, isTotalRow: true);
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

    public byte[] GenerateAllCustomersBalancePdf(IReadOnlyList<Customer> customers, ReportOptions options)
    {
        return BuildAllCustomersBalanceDocument(customers, options).GeneratePdf();
    }

    public IReadOnlyList<byte[]> GenerateAllCustomersBalancePreviewImages(IReadOnlyList<Customer> customers, ReportOptions options)
    {
        return BuildAllCustomersBalanceDocument(customers, options)
            .GenerateImages(new ImageGenerationSettings { ImageFormat = ImageFormat.Png, RasterDpi = 150 }).ToList();
    }

    private static Document BuildAllCustomersBalanceDocument(IReadOnlyList<Customer> customers, ReportOptions options)
    {
        ReportFormatting.EnsureLicense();
        var urduNums = options.UseUrduNumerals;
        var now = DateTime.Now;
        var timeText = urduNums
            ? ReportFormatting.FormatInt(now.Hour, true) + ":" + now.Minute.ToString("D2")
            : now.ToString("hh:mm tt");

        var totalReceivable = customers.Where(c => c.CurrentBalance > 0).Sum(c => c.CurrentBalance);
        var totalPayable = customers.Where(c => c.CurrentBalance < 0).Sum(c => Math.Abs(c.CurrentBalance));
        var netTotal = customers.Sum(c => c.CurrentBalance);

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(options.IsLandscape ? PageSizes.A4.Landscape() : PageSizes.A4);
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontFamily("Calibri", "Noto Naskh Arabic").FontSize(10).FontColor("#0F172A"));
                page.ContentFromRightToLeft();

                page.Header().Column(col =>
                {
                    col.Item().AlignCenter().Text(options.BusinessName)
                        .FontSize(19).Bold().FontColor(PrimaryHex);
                    col.Item().AlignCenter().Text("تمام کسٹمرز بیلنس رپورٹ")
                        .FontSize(12).SemiBold().FontColor("#334155");

                    col.Item().PaddingTop(4).Row(meta =>
                    {
                        meta.RelativeItem().AlignRight().Text($"کل کسٹمرز: {ReportFormatting.FormatInt(customers.Count, urduNums)}")
                            .FontSize(9).SemiBold().FontColor("#475569");
                        meta.RelativeItem().AlignLeft().Text($"پرنٹ تاریخ و وقت: {ReportFormatting.FormatDate(now, urduNums)}   •   {timeText}")
                            .FontSize(9).SemiBold().FontColor("#475569");
                    });

                    col.Item().PaddingTop(6).BorderBottom(2).BorderColor(GoldHex);
                });

                page.Content().PaddingVertical(10).Column(col =>
                {
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.ConstantColumn(82);
                            cols.RelativeColumn(2);
                            cols.ConstantColumn(100);
                            cols.ConstantColumn(105);
                            cols.ConstantColumn(86);
                        });

                        table.Header(header =>
                        {
                            void HeaderCell(string text, bool alignCenter = false)
                            {
                                var c = header.Cell()
                                    .Background(PrimaryHex)
                                    .BorderBottom(2)
                                    .BorderColor(GoldHex)
                                    .PaddingVertical(8)
                                    .PaddingHorizontal(7)
                                    .AlignMiddle();
                                var t = alignCenter ? c.AlignCenter().Text(text) : c.AlignRight().Text(text);
                                t.FontColor("#FFFFFF").Bold().FontSize(9.5f);
                            }

                            HeaderCell("اکاؤنٹ نمبر");
                            HeaderCell("نام");
                            HeaderCell("فون نمبر");
                            HeaderCell("بقایا");
                            HeaderCell("حیثیت", alignCenter: true);
                        });

                        for (var i = 0; i < customers.Count; i++)
                        {
                            var c = customers[i];
                            var bg = i % 2 == 1 ? ZebraHex : "#FFFFFF";
                            var (status, color, pillBg) = c.CurrentBalance switch
                            {
                                > 0 => ("لینے ہیں", BanamHex, "#FEE2E2"),
                                < 0 => ("دینے ہیں", JamaHex, "#DCFCE7"),
                                _ => ("برابر", "#475569", "#F1F5F9")
                            };

                            IContainer RowCell() => table.Cell()
                                .Background(bg)
                                .BorderBottom(0.5f)
                                .BorderColor("#E2E8F0")
                                .MinHeight(24)
                                .PaddingVertical(5)
                                .PaddingHorizontal(7)
                                .AlignMiddle();

                            RowCell().AlignRight().Text(c.AccountNumber).FontSize(9).SemiBold().FontColor(PrimaryHex);
                            RowCell().AlignRight().Text(c.Name).Bold().FontSize(9.5f);
                            RowCell().AlignRight().Text(string.IsNullOrWhiteSpace(c.Phone) ? "-" : c.Phone).FontSize(9).FontColor("#475569");
                            RowCell().AlignRight().Text(ReportFormatting.FormatMoney(Math.Abs(c.CurrentBalance), urduNums))
                                .FontColor(color).Bold().FontSize(9.5f);
                            RowCell().AlignCenter().Background(pillBg).PaddingVertical(2).PaddingHorizontal(6).AlignCenter()
                                .Text(status).FontColor(color).SemiBold().FontSize(8.5f);
                        }
                    });

                    col.Item().PaddingTop(14).Row(summary =>
                    {
                        summary.RelativeItem().Background("#FEE2E2").Border(0.75f).BorderColor(BanamHex).Padding(10).Column(box =>
                        {
                            box.Item().Text("کل لینے ہیں (بنام)").FontSize(8.5f).FontColor("#475569");
                            box.Item().PaddingTop(2).Text(ReportFormatting.FormatMoney(totalReceivable, urduNums))
                                .FontSize(12.5f).Bold().FontColor(BanamHex);
                        });

                        summary.ConstantItem(10);

                        summary.RelativeItem().Background("#DCFCE7").Border(0.75f).BorderColor(JamaHex).Padding(10).Column(box =>
                        {
                            box.Item().Text("کل دینے ہیں (جمع)").FontSize(8.5f).FontColor("#475569");
                            box.Item().PaddingTop(2).Text(ReportFormatting.FormatMoney(totalPayable, urduNums))
                                .FontSize(12.5f).Bold().FontColor(JamaHex);
                        });

                        summary.ConstantItem(10);

                        var netLabel = netTotal > 0 ? "بنام" : netTotal < 0 ? "جمع" : string.Empty;
                        var netText = ReportFormatting.FormatMoney(Math.Abs(netTotal), urduNums);
                        summary.RelativeItem().Background("#E6F4F1").Border(0.75f).BorderColor(PrimaryHex).Padding(10).Column(box =>
                        {
                            box.Item().Text("خالص بقایا").FontSize(8.5f).FontColor("#475569");
                            box.Item().PaddingTop(2).Text(string.IsNullOrEmpty(netLabel) ? netText : $"{netText}  ({netLabel})")
                                .FontSize(12.5f).Bold().FontColor(PrimaryHex);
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
        });

        return doc;
    }
}
