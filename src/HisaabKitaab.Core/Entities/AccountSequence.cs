namespace HisaabKitaab.Core.Entities;

/// <summary>
/// Monotonic sequence counter for generating unique customer account numbers (HK-000001).
/// Never decremented or reused even if customers are deleted.
/// </summary>
public class AccountSequence
{
    public int Id { get; set; } = 1;
    public int LastNumber { get; set; }
}
