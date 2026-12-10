using Commands.Handlers.FinancialYear.CloseFinancialYear;

using Domain;
using Domain.Interfaces;

using FluentAssertions;

using Microsoft.EntityFrameworkCore;

using Persistence.Repositories;

using Types;

using Xunit;

namespace Integration.Test.Transaction;

[Collection(nameof(SqlServerCollection))]
public class When_closing_a_financial_year : IAsyncLifetime
{
    private readonly SqlServerFixture _fixture;
    private readonly Domain.FinancialYear _year = new(new DateTimeOffset(new DateTime(2023, 9, 1)));
    private readonly CreditTransaction _transaction = new(
        "ACME Corp", Guid.NewGuid(), 10m,
        new DateTimeOffset(new DateTime(2023, 10, 1)),
        "A description",
        new List<TransactionAttachment>(),
        null,
        new List<TransactionTypeAmount> { new(TransactionType.CreditBankCosts, 10m) });

    public When_closing_a_financial_year(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        _year.AddTransaction(_transaction);

        using var context = _fixture.CreateContext();
        context.FinancialYears.Add(_year);
        context.Set<Domain.Transaction>().Add(_transaction);
        await context.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task It_should_close_the_year_and_mark_its_transactions_as_read_only()
    {
        using (var context = _fixture.CreateContext())
        {
            var handler = new CloseFinancialYearHandler(new FinancialYearRepository(context));
            await handler.Handle(new CloseFinancialYearCommand(_year.Id), CancellationToken.None);
        }

        using var verificationContext = _fixture.CreateContext();
        var verificationYear = await verificationContext.FinancialYears
            .Include(y => y.Transactions)
            .SingleAsync(y => y.Id == _year.Id);
        verificationYear.IsClosed.Should().BeTrue();
        verificationYear.Transactions.Should().ContainSingle().Which.ReadOnly.Should().BeTrue();
    }

    [Fact]
    public async Task It_should_be_idempotent()
    {
        using (var context = _fixture.CreateContext())
        {
            var handler = new CloseFinancialYearHandler(new FinancialYearRepository(context));
            await handler.Handle(new CloseFinancialYearCommand(_year.Id), CancellationToken.None);
            await handler.Handle(new CloseFinancialYearCommand(_year.Id), CancellationToken.None);
        }

        using var verificationContext = _fixture.CreateContext();
        var verificationYear = await verificationContext.FinancialYears
            .SingleAsync(y => y.Id == _year.Id);
        verificationYear.IsClosed.Should().BeTrue();
    }
}
