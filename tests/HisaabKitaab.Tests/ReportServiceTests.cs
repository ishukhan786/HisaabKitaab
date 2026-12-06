using HisaabKitaab.Core.Entities;
using HisaabKitaab.Reports.Models;
using HisaabKitaab.Reports.Services;

namespace HisaabKitaab.Tests;

public class ReportServiceTests
{
    [Fact]
    public void HisaabRegisterReport_GeneratesValidPdf_For16EntriesAcross2Pages()
    {
        var service = new HisaabRegisterReportService();
        var entries = Enumerable.Range(1, 16)
            .Select(i => new HisaabRegisterEntry
            {
                SerialNo = i,
                Date = new DateTime(2026, 5, i),
                Sender = $"Sender {i}",
                Receiver = $"Receiver {i}",
                Address = "Lahore",
                Dirham = 100m * i,
                Pkr = 7000m * i,
                Baqaya = 500m * i
            })
            .ToList();

        var pdf = service.GenerateRegisterLandscapePdf(entries, null, null, new ReportOptions
        {
            BusinessName = "Test Business",
            IsUrdu = true,
            UseUrduNumerals = false
        });

        Assert.NotNull(pdf);
        Assert.True(pdf.Length > 1000);
        // PDF header signature %PDF-
        Assert.Equal((byte)'%', pdf[0]);
        Assert.Equal((byte)'P', pdf[1]);
        Assert.Equal((byte)'D', pdf[2]);
        Assert.Equal((byte)'F', pdf[3]);
    }

    [Fact]
    public void CustomerAndRoznamchaReports_GenerateValidPdf()
    {
        var custService = new CustomerReportService();
        var rozService = new RoznamchaReportService();
        var opts = new ReportOptions { BusinessName = "HisaabKitaab", IsUrdu = false };

        var custPdf = custService.GenerateCustomerStatementPdf(
            new Customer { AccountNumber = "2026-001", Name = "Ahmed" },
            new List<CustomerLedgerEntry>
            {
                new() { Date = DateTime.Today, Details = "Test", Banam = 500m, Jama = 0m, Baqaya = 500m }
            },
            null, null, opts);

        var rozPdf = rozService.GenerateDailyReportPdf(
            DateTime.Today, 1000m,
            new List<RoznamchaEntry>
            {
                new() { SerialNo = 1, Date = DateTime.Today, Details = "Cash", Jama = 200m, Baqaya = 1200m }
            },
            opts);

        Assert.True(custPdf.Length > 1000);
        Assert.True(rozPdf.Length > 1000);
    }

    [Fact]
    public void HisaabRegisterReport_SupportsPortraitAndPreviewImages()
    {
        var service = new HisaabRegisterReportService();
        var entries = Enumerable.Range(1, 16)
            .Select(i => new HisaabRegisterEntry
            {
                SerialNo = i,
                Date = new DateTime(2026, 5, i),
                Sender = $"Sender {i}",
                Receiver = $"Receiver {i}",
                Address = "Lahore",
                Dirham = 100m * i,
                Pkr = 7000m * i,
                Baqaya = 500m * i
            })
            .ToList();

        var portraitOpts = new ReportOptions
        {
            BusinessName = "Test Business",
            IsUrdu = true,
            IsLandscape = false
        };

        var pdf = service.GenerateRegisterLandscapePdf(entries, null, null, portraitOpts);
        Assert.NotNull(pdf);
        Assert.True(pdf.Length > 1000);

        var images = service.GenerateRegisterPreviewImages(entries, null, null, portraitOpts);
        Assert.Equal(2, images.Count);
        Assert.All(images, img => Assert.True(img.Length > 1000));
    }

    [Fact]
    public void PartiesSummaryReport_GeneratesValidPdfAndPreviewImages()
    {
        var service = new HisaabRegisterReportService();
        var items = new List<PartySummaryReportItem>
        {
            new("Party A", "PKR", 5, 1000m, 200m, 15000m),
            new("Party B", "درہم", 3, 500m, 100m, 7500m)
        };
        var opts = new ReportOptions { BusinessName = "Test Business", IsLandscape = false };

        var pdf = service.GeneratePartiesSummaryPdf(items, "مکمل", opts);
        Assert.True(pdf.Length > 1000);

        var images = service.GeneratePartiesSummaryPreviewImages(items, "مکمل", opts);
        Assert.Single(images);
        Assert.True(images[0].Length > 1000);
    }

    [Fact]
    public void CustomerStatement_MultiPageAndFilteredOpeningBalance_GeneratesExpectedPages()
    {
        var custService = new CustomerReportService();
        var customer = new Customer { AccountNumber = "2026-001", Name = "Usman", CurrentBalance = 2000m };
        var entries = Enumerable.Range(1, 20)
            .Select(i => new CustomerLedgerEntry
            {
                Date = new DateTime(2026, 6, i),
                Details = $"Entry {i}",
                Banam = 100m,
                Jama = 0m,
                Baqaya = 500m + (100m * i)
            })
            .ToList();

        var opts = new ReportOptions { BusinessName = "Test", IsLandscape = false };
        var images = custService.GenerateCustomerStatementPreviewImages(
            customer,
            entries,
            new DateTime(2026, 6, 1),
            new DateTime(2026, 6, 20),
            opts,
            openingBalance: 500m);

        Assert.Equal(2, images.Count);
        Assert.All(images, img => Assert.True(img.Length > 1000));
    }
}
