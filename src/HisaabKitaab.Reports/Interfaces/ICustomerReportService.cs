using HisaabKitaab.Core.Entities;
using HisaabKitaab.Reports.Models;

namespace HisaabKitaab.Reports.Interfaces;

public interface ICustomerReportService
{
    byte[] GenerateCustomerStatementPdf(
        Customer customer,
        IReadOnlyList<CustomerLedgerEntry> entries,
        DateTime? from,
        DateTime? to,
        ReportOptions options,
        decimal openingBalance = 0m);

    byte[] GenerateAllCustomersBalancePdf(
        IReadOnlyList<Customer> customers,
        ReportOptions options);

    IReadOnlyList<byte[]> GenerateCustomerStatementPreviewImages(
        Customer customer,
        IReadOnlyList<CustomerLedgerEntry> entries,
        DateTime? from,
        DateTime? to,
        ReportOptions options,
        decimal openingBalance = 0m);

    IReadOnlyList<byte[]> GenerateAllCustomersBalancePreviewImages(
        IReadOnlyList<Customer> customers,
        ReportOptions options);
}
