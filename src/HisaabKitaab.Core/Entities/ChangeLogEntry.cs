namespace HisaabKitaab.Core.Entities;

/// <summary>
/// Simple local change log for auditability (what changed and when).
/// </summary>
public class ChangeLogEntry
{
    public int Id { get; set; }
    public string EntityName { get; set; } = string.Empty;
    public int EntityId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}
