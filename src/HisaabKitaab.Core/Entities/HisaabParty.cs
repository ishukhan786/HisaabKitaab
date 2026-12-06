namespace HisaabKitaab.Core.Entities;

/// <summary>
/// Party / account group for Hisaab Register entries with its own currency (e.g. PKR, Afghani).
/// </summary>
public class HisaabParty : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Currency { get; set; } = "روپے (PKR)";
    public int StartingSerialNo { get; set; } = 1;

    public ICollection<HisaabRegisterEntry> Entries { get; set; } = new List<HisaabRegisterEntry>();
}
