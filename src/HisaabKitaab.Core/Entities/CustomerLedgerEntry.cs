namespace HisaabKitaab.Core.Entities;

/// <summary>
/// Single ledger transaction row for a customer in Customers Khata.
/// </summary>
public class CustomerLedgerEntry : BaseEntity
{
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public DateTime Date { get; set; } = DateTime.Today;
    public string Details { get; set; } = string.Empty;
    public decimal Banam { get; set; }
    public decimal Jama { get; set; }
    public decimal Baqaya { get; set; }
    public int SortOrder { get; set; }
}
