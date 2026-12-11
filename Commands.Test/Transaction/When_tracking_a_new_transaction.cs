using Domain;

using FluentAssertions;

using Microsoft.EntityFrameworkCore;

using Persistence.Repositories;

using Types;

using Xunit;

namespace Commands.Test.Transaction;

/// <summary>
/// A transaction created in code has a client-generated key. When it is added
/// to a financial year that is already tracked by the context, EF Core
/// discovers it through the financial year's transactions collection and,
/// because the key is already set, treats it as an *existing* entity: no
/// INSERT is issued for it while its owned transaction type amounts are still
/// inserted, violating their foreign key. The repository contract therefore
/// requires the transaction to be tracked explicitly as a new entity.
/// </summary>
public class When_tracking_a_new_transaction_through_a_tracked_financial_year : IDisposable
{
    private readonly TestHaSpManContext _context = TestHaSpManContext.Create();
    private readonly FinancialYearRepository _repository;

    public When_tracking_a_new_transaction_through_a_tracked_financial_year()
    {
        var financialYear = new Domain.FinancialYear(new DateTimeOffset(new DateTime(2024, 9, 1)));
        _context.FinancialYears.Add(financialYear);
        _context.SaveChanges();
        _repository = new FinancialYearRepository(_context);
    }

    public void Dispose() => _context.Dispose();

    private DebitTransaction CreateTransaction() => new(
        "ACME Corp", Guid.NewGuid(), 10m, DateTimeOffset.Now.AddDays(-1),
        "A description", new List<Domain.TransactionAttachment>(), null,
        new List<Domain.TransactionTypeAmount> { new(TransactionType.DebitDonation, 10m) });

    [Fact]
    public void It_should_track_the_transaction_as_added()
    {
        var financialYear = _context.FinancialYears.Single();
        var transaction = CreateTransaction();

        financialYear.AddTransaction(transaction);

        _repository.Add(financialYear);

        _context.ChangeTracker.DetectChanges();
        _context.ChangeTracker.Entries<Domain.Transaction>()
            .Should().ContainSingle(e => e.State == EntityState.Added);
    }

    [Fact]
    public void It_should_add_the_transaction_to_the_financial_year()
    {
        var financialYear = _context.FinancialYears.Single();
        var transaction = CreateTransaction();

        financialYear.AddTransaction(transaction);

        _repository.Add(financialYear);

        financialYear.Transactions.Should().Contain(transaction);
    }
}
