using HisaabKitaab.Core.Entities;
using HisaabKitaab.Core.Helpers;
using HisaabKitaab.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HisaabKitaab.Data.Repositories;

public class CustomerRepository : RepositoryBase<Customer>, ICustomerRepository
{
    public CustomerRepository(AppDbContext context) : base(context) { }

    public async Task<string> GenerateNextAccountNumberAsync(CancellationToken cancellationToken = default)
    {
        var year = DateTime.Now.Year;
        var seq = await Context.AccountSequences.FirstOrDefaultAsync(s => s.Id == year, cancellationToken);
        if (seq is null)
        {
            seq = new AccountSequence { Id = year, LastNumber = 0 };
            Context.AccountSequences.Add(seq);
        }

        seq.LastNumber++;
        await Context.SaveChangesAsync(cancellationToken);
        return $"{year}-{seq.LastNumber:D3}";
    }

    public async Task<int> GetCountAsync(CancellationToken cancellationToken = default)
        => await Context.Customers.CountAsync(cancellationToken);

    public async Task<IReadOnlyList<Customer>> SearchAsync(string? query, CancellationToken cancellationToken = default)
    {
        var all = await Context.Customers.AsNoTracking().ToListAsync(cancellationToken);

        IEnumerable<Customer> filtered = all;
        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();
            filtered = all.Where(c =>
                UrduTextHelper.ContainsNormalized(c.Name, term) ||
                UrduTextHelper.ContainsNormalized(c.AccountNumber, term) ||
                UrduTextHelper.ContainsNormalized(c.Phone, term));
        }

        return filtered.OrderBy(c => c.Name, UrduTextHelper.UrduComparer).ToList();
    }

    public async Task<IReadOnlyList<CustomerLedgerEntry>> GetLedgerEntriesAsync(
        int customerId, DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default)
    {
        var q = Context.CustomerLedgerEntries
            .AsNoTracking()
            .Where(e => e.CustomerId == customerId);

        if (from.HasValue) q = q.Where(e => e.Date >= from.Value.Date);
        if (to.HasValue) q = q.Where(e => e.Date <= to.Value.Date);

        return await q.OrderBy(e => e.Date).ThenBy(e => e.SortOrder).ThenBy(e => e.Id).ToListAsync(cancellationToken);
    }

    public async Task<CustomerLedgerEntry> AddLedgerEntryAsync(CustomerLedgerEntry entry, CancellationToken cancellationToken = default)
    {
        entry.Date = entry.Date.Date;
        entry.CreatedAt = DateTime.UtcNow;
        Context.CustomerLedgerEntries.Add(entry);
        await Context.SaveChangesAsync(cancellationToken);
        await RecalculateCustomerBalancesFromDateAsync(entry.CustomerId, entry.Date, cancellationToken);
        return entry;
    }

    public async Task UpdateLedgerEntryAsync(CustomerLedgerEntry entry, CancellationToken cancellationToken = default)
    {
        var tracked = await Context.CustomerLedgerEntries.FirstOrDefaultAsync(e => e.Id == entry.Id, cancellationToken);
        var recalcFrom = entry.Date.Date;
        if (tracked is not null)
        {
            if (tracked.Date.Date < recalcFrom)
                recalcFrom = tracked.Date.Date;
            tracked.Date = entry.Date.Date;
            tracked.Details = entry.Details;
            tracked.Banam = entry.Banam;
            tracked.Jama = entry.Jama;
            tracked.SortOrder = entry.SortOrder;
            tracked.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            entry.Date = entry.Date.Date;
            entry.UpdatedAt = DateTime.UtcNow;
            Context.CustomerLedgerEntries.Update(entry);
        }

        await Context.SaveChangesAsync(cancellationToken);
        await RecalculateCustomerBalancesFromDateAsync(entry.CustomerId, recalcFrom, cancellationToken);
    }

    public async Task DeleteLedgerEntryAsync(int entryId, CancellationToken cancellationToken = default)
    {
        var entry = await Context.CustomerLedgerEntries.FirstOrDefaultAsync(e => e.Id == entryId, cancellationToken);
        if (entry is null) return;

        var affectedDate = entry.Date.Date;
        entry.IsDeleted = true;
        entry.DeletedAt = DateTime.UtcNow;
        entry.UpdatedAt = DateTime.UtcNow;
        await Context.SaveChangesAsync(cancellationToken);
        await RecalculateCustomerBalancesFromDateAsync(entry.CustomerId, affectedDate, cancellationToken);
    }

    public async Task RecalculateCustomerBalancesAsync(int customerId, CancellationToken cancellationToken = default)
        => await RecalculateCustomerBalancesFromDateAsync(customerId, DateTime.MinValue, cancellationToken);

    private async Task RecalculateCustomerBalancesFromDateAsync(int customerId, DateTime fromDate, CancellationToken cancellationToken = default)
    {
        var d = fromDate.Date;
        decimal running = 0m;

        if (d > DateTime.MinValue)
        {
            var prevBaqaya = await Context.CustomerLedgerEntries
                .AsNoTracking()
                .Where(e => e.CustomerId == customerId && e.Date < d)
                .OrderByDescending(e => e.Date)
                .ThenByDescending(e => e.SortOrder)
                .ThenByDescending(e => e.Id)
                .Select(e => (decimal?)e.Baqaya)
                .FirstOrDefaultAsync(cancellationToken);

            running = prevBaqaya ?? 0m;
        }

        var entries = await Context.CustomerLedgerEntries
            .Where(e => e.CustomerId == customerId && e.Date >= d)
            .OrderBy(e => e.Date)
            .ThenBy(e => e.SortOrder)
            .ThenBy(e => e.Id)
            .ToListAsync(cancellationToken);

        foreach (var item in entries)
        {
            running += item.Banam - item.Jama;
            if (item.Baqaya != running)
                item.Baqaya = running;
        }

        var customer = await Context.Customers.FirstOrDefaultAsync(c => c.Id == customerId, cancellationToken);
        if (customer is not null && customer.CurrentBalance != running)
        {
            customer.CurrentBalance = running;
            customer.UpdatedAt = DateTime.UtcNow;
        }

        await Context.SaveChangesAsync(cancellationToken);
    }
}
