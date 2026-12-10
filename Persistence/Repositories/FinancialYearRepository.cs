using Domain;
using Domain.Interfaces;

using Microsoft.EntityFrameworkCore;

namespace Persistence.Repositories;

public class FinancialYearRepository : IFinancialYearRepository
{

    private readonly HaSpManContext _context;

    public FinancialYearRepository(HaSpManContext context)
    {

        _context = context;
    }

    public Task<FinancialYear?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _context.FinancialYears
            .Include(x => x.Transactions)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task<FinancialYear?> GetTransactionAsync(Guid transactionId, CancellationToken cancellationToken)
    {
        return _context.FinancialYears
            .Include(x => x.Transactions.Where(t => t.Id == transactionId))
            .FirstOrDefaultAsync(x => x.Transactions.Any(t => t.Id == transactionId), cancellationToken);
    }

    public void Add(FinancialYear financialYear)
    {
        _context.FinancialYears.Add(financialYear);
    }

    public void AddTransaction(FinancialYear financialYear, Transaction transaction)
    {
        financialYear.AddTransaction(transaction);
        // The transaction's key is client-generated, so discovering it through
        // the financial year graph would mark it as an existing entity and no
        // INSERT would be issued for it. Track it explicitly as new instead.
        _context.Set<Transaction>().Add(transaction);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }

    public Task<FinancialYear?> GetMostRecentAsync(CancellationToken cancellationToken)
    {
        return _context.FinancialYears
            .Include(f => f.Transactions)
            .OrderByDescending(x => x.StartDate)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<FinancialYear?> GetFinancialYearByTransactionId(Guid transactionId, CancellationToken cancellationToken)
    {
        return _context.FinancialYears
            .Include(f => f.Transactions)
            .SingleOrDefaultAsync(x => x.Transactions.Any(t => t.Id == transactionId), cancellationToken);
    }
}