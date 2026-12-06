namespace HisaabKitaab.Core.Entities;

/// <summary>
/// Money-transfer entry in the Hisaab Register.
/// </summary>
public class HisaabRegisterEntry : BaseEntity
{
    public int? PartyId { get; set; }
    public HisaabParty? Party { get; set; }

    public int SerialNo { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
    public string Sender { get; set; } = string.Empty;
    public string Receiver { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public decimal Baqaya { get; set; }
    public string? BaqayaNote { get; set; }
    public decimal Dirham { get; set; }
    public decimal Pkr { get; set; }
}
