using HisaabKitaab.Core.Entities;

namespace HisaabKitaab.Core.Interfaces;

public interface ICustomerRepository : IRepository<Customer>
{
    Task<string> GenerateNextAccountNumberAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Customer>> SearchAsync(string? query, CancellationToken cancellationToken = default);
    Task<int> GetCountAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CustomerLedgerEntry>> GetLedgerEntriesAsync(int customerId, DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default);
    Task<CustomerLedgerEntry> AddLedgerEntryAsync(CustomerLedgerEntry entry, CancellationToken cancellationToken = default);
    Task UpdateLedgerEntryAsync(CustomerLedgerEntry entry, CancellationToken cancellationToken = default);
    Task DeleteLedgerEntryAsync(int entryId, CancellationToken cancellationToken = default);
    Task RecalculateCustomerBalancesAsync(int customerId, CancellationToken cancellationToken = default);
}
