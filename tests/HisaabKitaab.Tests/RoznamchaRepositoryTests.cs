using HisaabKitaab.Core.Entities;
using HisaabKitaab.Data.Repositories;
using HisaabKitaab.Tests.Helpers;

namespace HisaabKitaab.Tests;

public class RoznamchaRepositoryTests
{
    [Fact]
    public async Task OpeningBalance_CarriesForwardAndRecalculatesAcrossDays()
    {
        using var fixture = new SqliteTestFixture();
        var repo = new RoznamchaRepository(fixture.Context);

        var day1 = new DateTime(2026, 5, 1);
        var day2 = new DateTime(2026, 5, 2);

        var d1e1 = await repo.AddAsync(new RoznamchaEntry
        {
            Date = day1,
            Details = "Cash In",
            Jama = 5000m,
            Banam = 0m,
            SortOrder = 1
        });
        await repo.RecalculateFromDateAsync(day1);

        await repo.AddAsync(new RoznamchaEntry
        {
            Date = day2,
            Details = "Expense",
            Jama = 0m,
            Banam = 1200m,
            SortOrder = 1
        });
        await repo.RecalculateFromDateAsync(day2);

        Assert.Equal(5000m, await repo.GetOpeningBalanceAsync(day2));

        var day2Entries = await repo.GetByDateAsync(day2);
        Assert.Single(day2Entries);
        Assert.Equal(3800m, day2Entries[0].Baqaya);

        // Edit day1 entry and recalculate from day1
        d1e1.Jama = 7000m;
        await repo.UpdateAsync(d1e1);
        await repo.RecalculateFromDateAsync(day1);

        Assert.Equal(7000m, await repo.GetOpeningBalanceAsync(day2));
        day2Entries = await repo.GetByDateAsync(day2);
        Assert.Equal(5800m, day2Entries[0].Baqaya);
    }

    [Fact]
    public async Task SaveNaqdCash_And_UpdateDetachedEntry_WorksCleanly()
    {
        using var fixture = new SqliteTestFixture();
        var repo = new RoznamchaRepository(fixture.Context);
        var day = new DateTime(2026, 6, 1);

        var added = await repo.AddAsync(new RoznamchaEntry
        {
            Date = day,
            Details = "Cash",
            Jama = 1000m,
            SortOrder = 1
        });
        await repo.RecalculateFromDateAsync(day);

        await repo.UpdateAsync(new RoznamchaEntry
        {
            Id = added.Id,
            Date = day,
            SerialNo = 1,
            Details = "Cash Updated",
            Jama = 1500m,
            SortOrder = 1
        });
        await repo.RecalculateFromDateAsync(day);

        await repo.SaveNaqdCashAsync(day, 1450m);
        Assert.Equal(1450m, await repo.GetNaqdCashAsync(day));

        var entries = await repo.GetByDateAsync(day);
        Assert.Equal(1500m, entries[0].Baqaya);
    }
}
