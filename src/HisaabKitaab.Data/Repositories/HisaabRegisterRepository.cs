using HisaabKitaab.Core.Entities;
using HisaabKitaab.Core.Helpers;
using HisaabKitaab.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HisaabKitaab.Data.Repositories;

public class HisaabRegisterRepository : RepositoryBase<HisaabRegisterEntry>, IHisaabRegisterRepository
{
    public HisaabRegisterRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<HisaabParty>> GetPartiesAsync(CancellationToken cancellationToken = default)
    {
        var list = await Context.HisaabParties.AsNoTracking().ToListAsync(cancellationToken);
        return list.OrderBy(p => p.Name, UrduTextHelper.UrduComparer).ToList();
    }

    public async Task<HisaabParty> AddPartyAsync(HisaabParty party, CancellationToken cancellationToken = default)
    {
        if (party.StartingSerialNo < 1) party.StartingSerialNo = 1;
        party.CreatedAt = DateTime.UtcNow;
        Context.HisaabParties.Add(party);
        await Context.SaveChangesAsync(cancellationToken);
        return party;
    }

    public async Task UpdatePartyAsync(HisaabParty party, CancellationToken cancellationToken = default)
    {
        var tracked = await Context.HisaabParties.FirstOrDefaultAsync(p => p.Id == party.Id, cancellationToken);
        if (tracked is null) return;

        tracked.Name = party.Name.Trim();
        tracked.Currency = string.IsNullOrWhiteSpace(party.Currency) ? "PKR" : party.Currency.Trim();
        tracked.StartingSerialNo = Math.Max(1, party.StartingSerialNo);
        tracked.UpdatedAt = DateTime.UtcNow;
        await Context.SaveChangesAsync(cancellationToken);
        await ResequencePartySerialsAsync(party.Id, cancellationToken);
    }

    public async Task UpdatePartyStartingSerialAsync(int partyId, int startingSerialNo, CancellationToken cancellationToken = default)
    {
        var party = await Context.HisaabParties.FirstOrDefaultAsync(p => p.Id == partyId, cancellationToken);
        if (party is null) return;

        party.StartingSerialNo = Math.Max(1, startingSerialNo);
        party.UpdatedAt = DateTime.UtcNow;
        await Context.SaveChangesAsync(cancellationToken);
        await ResequencePartySerialsAsync(partyId, cancellationToken);
    }

    public async Task DeletePartyAsync(int partyId, CancellationToken cancellationToken = default)
    {
        var party = await Context.HisaabParties.FirstOrDefaultAsync(p => p.Id == partyId, cancellationToken);
        if (party is null) return;

        party.IsDeleted = true;
        party.DeletedAt = DateTime.UtcNow;
        party.UpdatedAt = DateTime.UtcNow;
        await Context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<HisaabRegisterEntry>> SearchAsync(
        string? query, DateTime? from = null, DateTime? to = null, int? partyId = null, CancellationToken cancellationToken = default)
    {
        var q = Context.HisaabRegisterEntries.AsNoTracking();

        if (partyId.HasValue) q = q.Where(e => e.PartyId == partyId.Value);
        if (from.HasValue) q = q.Where(e => e.Date >= from.Value.Date);
        if (to.HasValue) q = q.Where(e => e.Date <= to.Value.Date);

        var list = await q.OrderBy(e => e.SerialNo).ThenBy(e => e.Id).ToListAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();
            list = list.Where(e =>
                UrduTextHelper.ContainsNormalized(e.Sender, term) ||
                UrduTextHelper.ContainsNormalized(e.Receiver, term) ||
                UrduTextHelper.ContainsNormalized(e.Address, term)).ToList();
        }

        return list;
    }

    public async Task<int> GetNextSerialNoAsync(int? partyId = null, CancellationToken cancellationToken = default)
    {
        var startNo = await GetStartingSerialNoAsync(partyId, cancellationToken);
        var q = Context.HisaabRegisterEntries.AsQueryable();
        if (partyId.HasValue)
            q = q.Where(e => e.PartyId == partyId.Value);
        else
            q = q.Where(e => e.PartyId == null);

        var count = await q.CountAsync(cancellationToken);
        return startNo + count;
    }

    public async Task ResequencePartySerialsAsync(int? partyId = null, CancellationToken cancellationToken = default)
    {
        var startNo = await GetStartingSerialNoAsync(partyId, cancellationToken);
        var q = Context.HisaabRegisterEntries.AsQueryable();
        if (partyId.HasValue)
            q = q.Where(e => e.PartyId == partyId.Value);
        else
            q = q.Where(e => e.PartyId == null);

        var entries = await q
            .OrderBy(e => e.SerialNo)
            .ThenBy(e => e.Id)
            .ToListAsync(cancellationToken);

        var expectedSerial = startNo;
        var changed = false;
        foreach (var entry in entries)
        {
            if (entry.SerialNo != expectedSerial)
            {
                entry.SerialNo = expectedSerial;
                changed = true;
            }
            expectedSerial++;
        }

        if (changed)
            await Context.SaveChangesAsync(cancellationToken);
    }

    public override async Task SoftDeleteAsync(int id, string? summary = null, CancellationToken cancellationToken = default)
    {
        var entry = await Context.HisaabRegisterEntries
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

        await base.SoftDeleteAsync(id, summary, cancellationToken);

        if (entry is not null)
            await ResequencePartySerialsAsync(entry.PartyId, cancellationToken);
    }

    public override async Task RestoreAsync(int id, CancellationToken cancellationToken = default)
    {
        await base.RestoreAsync(id, cancellationToken);

        var entry = await Context.HisaabRegisterEntries
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

        if (entry is not null)
            await ResequencePartySerialsAsync(entry.PartyId, cancellationToken);
    }

    public async Task<(int? PreviousPartyId, int PreviousSerialNo, int NewSerialNo)?> TransferEntryToPartyAsync(
        int entryId, int targetPartyId, CancellationToken cancellationToken = default)
    {
        var entry = await Context.HisaabRegisterEntries.FirstOrDefaultAsync(e => e.Id == entryId, cancellationToken);
        if (entry is null || entry.PartyId == targetPartyId)
            return null;

        var previousPartyId = entry.PartyId;
        var previousSerialNo = entry.SerialNo;
        var nextSerial = await GetNextSerialNoAsync(targetPartyId, cancellationToken);

        entry.PartyId = targetPartyId;
        entry.SerialNo = nextSerial;
        entry.UpdatedAt = DateTime.UtcNow;

        await Context.SaveChangesAsync(cancellationToken);
        await ResequencePartySerialsAsync(previousPartyId, cancellationToken);
        return (previousPartyId, previousSerialNo, nextSerial);
    }

    public async Task RestoreEntryPartyAsync(
        int entryId, int? partyId, int serialNo, CancellationToken cancellationToken = default)
    {
        var entry = await Context.HisaabRegisterEntries.FirstOrDefaultAsync(e => e.Id == entryId, cancellationToken);
        if (entry is null) return;

        var currentPartyId = entry.PartyId;
        entry.PartyId = partyId;
        entry.SerialNo = serialNo;
        entry.UpdatedAt = DateTime.UtcNow;

        await Context.SaveChangesAsync(cancellationToken);
        await ResequencePartySerialsAsync(currentPartyId, cancellationToken);
        if (partyId != currentPartyId)
            await ResequencePartySerialsAsync(partyId, cancellationToken);
    }

    private async Task<int> GetStartingSerialNoAsync(int? partyId, CancellationToken cancellationToken)
    {
        if (!partyId.HasValue) return 1;

        var partyStart = await Context.HisaabParties
            .Where(p => p.Id == partyId.Value)
            .Select(p => (int?)p.StartingSerialNo)
            .FirstOrDefaultAsync(cancellationToken);

        return partyStart is > 0 ? partyStart.Value : 1;
    }
}
