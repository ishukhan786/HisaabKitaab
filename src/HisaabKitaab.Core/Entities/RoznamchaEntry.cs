namespace HisaabKitaab.Core.Entities;

/// <summary>
/// Daily Cash Book (Roznamcha) transaction row.
/// </summary>
public class RoznamchaEntry : BaseEntity
{
    public int SerialNo { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
    public string Details { get; set; } = string.Empty;
    public decimal Banam { get; set; }
    public decimal Jama { get; set; }
    public decimal Baqaya { get; set; }
    public int SortOrder { get; set; }
}
