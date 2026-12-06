using System.Data;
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

    public async Task<IReadOnlyList<string>> GetDistinctAddressesAsync(CancellationToken cancellationToken = default)
    {
        var raw = await Context.HisaabRegisterEntries
            .AsNoTracking()
            .Where(e => !string.IsNullOrEmpty(e.Address))
            .Select(e => e.Address)
            .Distinct()
            .Take(2000)
            .ToListAsync(cancellationToken);

        return raw
            .Select(a => a.Trim())
            .Where(a => !string.IsNullOrEmpty(a))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(a => a, UrduTextHelper.UrduComparer)
            .ToList();
    }

    public async Task<int> GetEntryCountByDateAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var d = date.Date;
        return await Context.HisaabRegisterEntries
            .Where(e => e.Date == d)
            .CountAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PartySummaryStats>> GetPartySummaryStatsAsync(
        DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default)
    {
        var conn = Context.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(cancellationToken);

        try
        {
            using var cmd = conn.CreateCommand();
            var sql = """
                SELECT PartyId,
                       COUNT(*) AS TotalEntries,
                       COALESCE(SUM(CAST(Baqaya AS REAL)), 0) AS TotalBaqaya,
                       COALESCE(SUM(CAST(Dirham AS REAL)), 0) AS TotalDirham,
                       COALESCE(SUM(CAST(Pkr AS REAL)), 0) AS TotalPkr
                FROM HisaabRegisterEntries
                WHERE IsDeleted = 0 AND PartyId IS NOT NULL
                """;

            if (from.HasValue)
            {
                sql += " AND Date >= @from";
                var pFrom = cmd.CreateParameter();
                pFrom.ParameterName = "@from";
                pFrom.Value = from.Value.Date.ToString("yyyy-MM-dd 00:00:00");
                cmd.Parameters.Add(pFrom);
            }

            if (to.HasValue)
            {
                sql += " AND Date <= @to";
                var pTo = cmd.CreateParameter();
                pTo.ParameterName = "@to";
                pTo.Value = to.Value.Date.ToString("yyyy-MM-dd 23:59:59.9999999");
                cmd.Parameters.Add(pTo);
            }

            sql += " GROUP BY PartyId;";
            cmd.CommandText = sql;

            var results = new List<PartySummaryStats>();
            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                results.Add(new PartySummaryStats(
                    PartyId: reader.GetInt32(0),
                    TotalEntries: reader.GetInt32(1),
                    TotalBaqaya: Math.Round(Convert.ToDecimal(reader.GetDouble(2)), 2),
                    TotalDirham: Math.Round(Convert.ToDecimal(reader.GetDouble(3)), 2),
                    TotalPkr: Math.Round(Convert.ToDecimal(reader.GetDouble(4)), 2)));
            }

            return results;
        }
        finally
        {
            if (shouldClose) await conn.CloseAsync();
        }
    }

    public async Task<int> GetNextSerialNoAsync(int? partyId = null, CancellationToken cancellationToken = default)
    {
        var startNo = await GetStartingSerialNoAsync(partyId, cancellationToken);
        var q = Context.HisaabRegisterEntries.AsNoTracking();
        if (partyId.HasValue)
            q = q.Where(e => e.PartyId == partyId.Value);
        else
            q = q.Where(e => e.PartyId == null);

        var maxSerial = await q.MaxAsync(e => (int?)e.SerialNo, cancellationToken);
        return maxSerial.HasValue ? Math.Max(startNo, maxSerial.Value + 1) : startNo;
    }

    public async Task ResequencePartySerialsAsync(int? partyId = null, CancellationToken cancellationToken = default)
    {
        var startNo = await GetStartingSerialNoAsync(partyId, cancellationToken);
        var conn = Context.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(cancellationToken);

        try
        {
            var partyClause = partyId.HasValue ? "PartyId = @partyId" : "PartyId IS NULL";

            // Fast O(log N) / index check: skip update completely if serials are already continuous
            using (var checkCmd = conn.CreateCommand())
            {
                checkCmd.CommandText = $"""
                    SELECT COUNT(*), COUNT(DISTINCT SerialNo), COALESCE(MIN(SerialNo), 0), COALESCE(MAX(SerialNo), 0)
                    FROM HisaabRegisterEntries
                    WHERE IsDeleted = 0 AND {partyClause};
                    """;
                if (partyId.HasValue)
                {
                    var p = checkCmd.CreateParameter();
                    p.ParameterName = "@partyId";
                    p.Value = partyId.Value;
                    checkCmd.Parameters.Add(p);
                }

                using var reader = await checkCmd.ExecuteReaderAsync(cancellationToken);
                if (await reader.ReadAsync(cancellationToken))
                {
                    var count = reader.GetInt32(0);
                    var distinctCount = reader.GetInt32(1);
                    var minSerial = reader.GetInt32(2);
                    var maxSerial = reader.GetInt32(3);

                    if (count == 0 || (distinctCount == count && minSerial == startNo && maxSerial == startNo + count - 1))
                        return;
                }
            }

            // SQL-side resequencing: zero EF Core entity tracking, handles 100k+ rows in milliseconds
            using var updateCmd = conn.CreateCommand();
            updateCmd.CommandText = $"""
                UPDATE HisaabRegisterEntries
                SET SerialNo = ranked.NewSerial
                FROM (
                    SELECT Id, (@startNo - 1) + ROW_NUMBER() OVER (ORDER BY SerialNo, Id) AS NewSerial
                    FROM HisaabRegisterEntries
                    WHERE IsDeleted = 0 AND {partyClause}
                ) AS ranked
                WHERE HisaabRegisterEntries.Id = ranked.Id
                  AND HisaabRegisterEntries.SerialNo != ranked.NewSerial;
                """;

            var pStart = updateCmd.CreateParameter();
            pStart.ParameterName = "@startNo";
            pStart.Value = startNo;
            updateCmd.Parameters.Add(pStart);

            if (partyId.HasValue)
            {
                var pParty = updateCmd.CreateParameter();
                pParty.ParameterName = "@partyId";
                pParty.Value = partyId.Value;
                updateCmd.Parameters.Add(pParty);
            }

            await updateCmd.ExecuteNonQueryAsync(cancellationToken);
            Context.ChangeTracker.Clear();
        }
        finally
        {
            if (shouldClose) await conn.CloseAsync();
        }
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
