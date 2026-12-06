using HisaabKitaab.Core.Entities;
using HisaabKitaab.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HisaabKitaab.Data.Repositories;

public class RoznamchaRepository : RepositoryBase<RoznamchaEntry>, IRoznamchaRepository
{
    public RoznamchaRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<RoznamchaEntry>> GetByDateAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var d = date.Date;
        return await Context.RoznamchaEntries
            .AsNoTracking()
            .Where(e => e.Date == d)
            .OrderBy(e => e.SortOrder)
            .ThenBy(e => e.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RoznamchaEntry>> GetByDateRangeAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        return await Context.RoznamchaEntries
            .AsNoTracking()
            .Where(e => e.Date >= from.Date && e.Date <= to.Date)
            .OrderBy(e => e.Date)
            .ThenBy(e => e.SortOrder)
            .ThenBy(e => e.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<decimal> GetOpeningBalanceAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var d = date.Date;
        var lastBaqaya = await Context.RoznamchaEntries
            .AsNoTracking()
            .Where(e => e.Date < d)
            .OrderByDescending(e => e.Date)
            .ThenByDescending(e => e.SortOrder)
            .ThenByDescending(e => e.Id)
            .Select(e => (decimal?)e.Baqaya)
            .FirstOrDefaultAsync(cancellationToken);

        return lastBaqaya ?? 0m;
    }

    public async Task<decimal?> GetNaqdCashAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var d = date.Date;
        return await Context.RoznamchaDailySummaries
            .AsNoTracking()
            .Where(s => s.Date == d)
            .Select(s => (decimal?)s.NaqdCash)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task SaveNaqdCashAsync(DateTime date, decimal naqdCash, CancellationToken cancellationToken = default)
    {
        var d = date.Date;
        var summary = await Context.RoznamchaDailySummaries.FirstOrDefaultAsync(s => s.Date == d, cancellationToken);
        if (summary is null)
        {
            summary = new RoznamchaDailySummary { Date = d, NaqdCash = naqdCash };
            Context.RoznamchaDailySummaries.Add(summary);
        }
        else
        {
            summary.NaqdCash = naqdCash;
        }
        await Context.SaveChangesAsync(cancellationToken);
    }

    public async Task RecalculateFromDateAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var d = date.Date;
        decimal running = await GetOpeningBalanceAsync(d, cancellationToken);

        var entries = await Context.RoznamchaEntries
            .Where(e => e.Date >= d)
            .OrderBy(e => e.Date)
            .ThenBy(e => e.SortOrder)
            .ThenBy(e => e.Id)
            .ToListAsync(cancellationToken);

        DateTime? currentDay = null;
        int serial = 0;
        foreach (var entry in entries)
        {
            if (currentDay != entry.Date)
            {
                currentDay = entry.Date;
                serial = 1;
            }
            else
            {
                serial++;
            }

            entry.SerialNo = serial;
            running += entry.Jama - entry.Banam;
            entry.Baqaya = running;
        }

        await Context.SaveChangesAsync(cancellationToken);
    }
}
