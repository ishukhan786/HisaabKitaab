using HisaabKitaab.Core.Entities;

namespace HisaabKitaab.Core.Interfaces;

public interface IHisaabRegisterRepository : IRepository<HisaabRegisterEntry>
{
    Task<IReadOnlyList<HisaabParty>> GetPartiesAsync(CancellationToken cancellationToken = default);
    Task<HisaabParty> AddPartyAsync(HisaabParty party, CancellationToken cancellationToken = default);
    Task UpdatePartyAsync(HisaabParty party, CancellationToken cancellationToken = default);
    Task UpdatePartyStartingSerialAsync(int partyId, int startingSerialNo, CancellationToken cancellationToken = default);
    Task DeletePartyAsync(int partyId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HisaabRegisterEntry>> SearchAsync(string? query, DateTime? from = null, DateTime? to = null, int? partyId = null, CancellationToken cancellationToken = default);
    Task<int> GetNextSerialNoAsync(int? partyId = null, CancellationToken cancellationToken = default);
    Task ResequencePartySerialsAsync(int? partyId = null, CancellationToken cancellationToken = default);
    Task<(int? PreviousPartyId, int PreviousSerialNo, int NewSerialNo)?> TransferEntryToPartyAsync(int entryId, int targetPartyId, CancellationToken cancellationToken = default);
    Task RestoreEntryPartyAsync(int entryId, int? partyId, int serialNo, CancellationToken cancellationToken = default);
}
