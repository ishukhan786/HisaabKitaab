namespace HisaabKitaab.Core.Entities;

/// <summary>
/// Stores counted physical cash (Naqd Cash) for a given Roznamcha date.
/// </summary>
public class RoznamchaDailySummary
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public decimal NaqdCash { get; set; }
}
