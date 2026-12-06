using HisaabKitaab.Core.Entities;

namespace HisaabKitaab.Core.Interfaces;

public interface IRoznamchaRepository : IRepository<RoznamchaEntry>
{
    Task<IReadOnlyList<RoznamchaEntry>> GetByDateAsync(DateTime date, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoznamchaEntry>> GetByDateRangeAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);
    Task<decimal> GetOpeningBalanceAsync(DateTime date, CancellationToken cancellationToken = default);
    Task<decimal?> GetNaqdCashAsync(DateTime date, CancellationToken cancellationToken = default);
    Task SaveNaqdCashAsync(DateTime date, decimal naqdCash, CancellationToken cancellationToken = default);
    Task RecalculateFromDateAsync(DateTime date, CancellationToken cancellationToken = default);
}
