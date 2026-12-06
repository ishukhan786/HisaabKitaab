namespace HisaabKitaab.Core.Entities;

/// <summary>
/// Customer account in Customers Khata.
/// </summary>
public class Customer : BaseEntity
{
    /// <summary>
    /// Auto-generated, unique, never reused (e.g., HK-000001).
    /// </summary>
    public string AccountNumber { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Address { get; set; }

    /// <summary>
    /// Cached running balance (positive = customer owes / Banam > Jama, negative = business owes / Jama > Banam, or configurable convention).
    /// </summary>
    public decimal CurrentBalance { get; set; }

    public ICollection<CustomerLedgerEntry> LedgerEntries { get; set; } = new List<CustomerLedgerEntry>();
}
