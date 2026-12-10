namespace Domain.Interfaces;

public interface IFinancialYearRepository
{
    Task<FinancialYear?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    void Add(FinancialYear financialYear);

    /// <summary>
    /// Adds a new transaction to the financial year so it is persisted with the
    /// next save. Implementations must track the transaction as a new entity:
    /// transactions created in code carry a client-generated key, so tracking
    /// them through the financial year graph alone would treat them as existing
    /// entities and no INSERT would be issued for them.
    /// </summary>
    void AddTransaction(FinancialYear financialYear, Transaction transaction);

    Task SaveChangesAsync(CancellationToken cancellationToken);
    Task<FinancialYear?> GetMostRecentAsync(CancellationToken cancellationToken);

    Task<FinancialYear?> GetFinancialYearByTransactionId(Guid transactionId, CancellationToken cancellationToken);
}