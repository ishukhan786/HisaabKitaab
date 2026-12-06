using HisaabKitaab.Core.Entities;
using HisaabKitaab.Data.Repositories;
using HisaabKitaab.Tests.Helpers;

namespace HisaabKitaab.Tests;

public class CustomerRepositoryTests
{
    [Fact]
    public async Task GenerateNextAccountNumber_NeverReusesDeletedNumber()
    {
        using var fixture = new SqliteTestFixture();
        var repo = new CustomerRepository(fixture.Context);

        var acc1 = await repo.GenerateNextAccountNumberAsync();
        var c1 = await repo.AddAsync(new Customer { AccountNumber = acc1, Name = "Ali" });
        await repo.SoftDeleteAsync(c1.Id);

        var acc2 = await repo.GenerateNextAccountNumberAsync();

        var year = DateTime.Now.Year;
        Assert.Equal($"{year}-001", acc1);
        Assert.Equal($"{year}-002", acc2);
    }

    [Fact]
    public async Task LedgerEditAndDelete_RecalculatesAllLaterBalances()
    {
        using var fixture = new SqliteTestFixture();
        var repo = new CustomerRepository(fixture.Context);

        var acc = await repo.GenerateNextAccountNumberAsync();
        var customer = await repo.AddAsync(new Customer { AccountNumber = acc, Name = "Tariq" });

        var e1 = await repo.AddLedgerEntryAsync(new CustomerLedgerEntry
        {
            CustomerId = customer.Id,
            Date = new DateTime(2026, 1, 1),
            Details = "Opening",
            Banam = 1000m,
            Jama = 0m,
            SortOrder = 1
        });
        var e2 = await repo.AddLedgerEntryAsync(new CustomerLedgerEntry
        {
            CustomerId = customer.Id,
            Date = new DateTime(2026, 1, 2),
            Details = "Payment",
            Banam = 0m,
            Jama = 400m,
            SortOrder = 2
        });
        var e3 = await repo.AddLedgerEntryAsync(new CustomerLedgerEntry
        {
            CustomerId = customer.Id,
            Date = new DateTime(2026, 1, 3),
            Details = "More",
            Banam = 500m,
            Jama = 0m,
            SortOrder = 3
        });

        var entries = await repo.GetLedgerEntriesAsync(customer.Id);
        Assert.Equal(1000m, entries[0].Baqaya);
        Assert.Equal(600m, entries[1].Baqaya);
        Assert.Equal(1100m, entries[2].Baqaya);

        // Delete middle entry (e2) and verify e3 recalculates to 1500
        await repo.DeleteLedgerEntryAsync(e2.Id);

        var updated = await repo.GetLedgerEntriesAsync(customer.Id);
        Assert.Equal(2, updated.Count);
        Assert.Equal(1000m, updated[0].Baqaya);
        Assert.Equal(1500m, updated[1].Baqaya);

        var reloadedCustomer = await repo.GetByIdAsync(customer.Id);
        Assert.Equal(1500m, reloadedCustomer!.CurrentBalance);
    }

    [Fact]
    public async Task UpdateLedgerEntry_WithDetachedInstance_DoesNotThrowChangeTrackerError()
    {
        using var fixture = new SqliteTestFixture();
        var repo = new CustomerRepository(fixture.Context);

        var acc = await repo.GenerateNextAccountNumberAsync();
        var customer = await repo.AddAsync(new Customer { AccountNumber = acc, Name = "Bilal" });

        var added = await repo.AddLedgerEntryAsync(new CustomerLedgerEntry
        {
            CustomerId = customer.Id,
            Date = DateTime.Today,
            Details = "Initial",
            Banam = 500m,
            Jama = 0m,
            SortOrder = 1
        });

        // Pass a brand new detached instance with same Id (mirrors ViewModel commit)
        await repo.UpdateLedgerEntryAsync(new CustomerLedgerEntry
        {
            Id = added.Id,
            CustomerId = customer.Id,
            Date = DateTime.Today,
            Details = "Updated",
            Banam = 800m,
            Jama = 0m,
            SortOrder = 1
        });

        var updated = await repo.GetLedgerEntriesAsync(customer.Id);
        Assert.Single(updated);
        Assert.Equal(800m, updated[0].Baqaya);
    }
}
