using AutoMapper;

using Domain;

using FluentAssertions;

using Microsoft.EntityFrameworkCore;

using Queries;
using Queries.Enums;
using Queries.Transactions.Handlers;
using Queries.Transactions.ViewModels;

using Types;

using Xunit;

using TransactionType = Queries.Transactions.ViewModels.TransactionType;
using TransactionAttachment = Domain.TransactionAttachment;
using TransactionTypeAmount = Domain.TransactionTypeAmount;

namespace Integration.Test.Transaction;

/// <summary>
/// The SQL Server database is shared across the whole test run, so every test
/// seeds rows carrying a unique token. The search string filters on that
/// token, keeping each test's assertions independent of other tests' data.
/// </summary>
[Collection(nameof(SqlServerCollection))]
public class When_querying_transactions : IAsyncLifetime
{
    private readonly SqlServerFixture _fixture;
    private readonly IMapper _mapper;
    private readonly string _token = Guid.NewGuid().ToString("N");
    private readonly Domain.FinancialYear _year = new(new DateTimeOffset(new DateTime(2024, 9, 1)));
    private readonly CreditTransaction _creditTransaction;
    private readonly DebitTransaction _debitTransaction;

    public When_querying_transactions(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _mapper = SqlServerFixture.CreateMapper();
        _creditTransaction = new CreditTransaction(
            $"Acme-{_token}", Guid.NewGuid(), 20m,
            new DateTimeOffset(new DateTime(2024, 10, 1)),
            $"Credit-{_token}",
            new List<TransactionAttachment>(),
            null,
            new List<TransactionTypeAmount> { new(Types.TransactionType.CreditBankCosts, 20m) });
        _debitTransaction = new DebitTransaction(
            $"Zenux-{_token}", Guid.NewGuid(), 30m,
            new DateTimeOffset(new DateTime(2024, 11, 1)),
            $"Debit-{_token}",
            new List<TransactionAttachment>(),
            null,
            new List<TransactionTypeAmount> { new(Types.TransactionType.DebitMemberFee, 30m) });
    }

    public async Task InitializeAsync()
    {
        _year.AddTransaction(_creditTransaction);
        _year.AddTransaction(_debitTransaction);

        using var context = _fixture.CreateContext();
        context.FinancialYears.Add(_year);
        context.Set<Domain.Transaction>().Add(_creditTransaction);
        context.Set<Domain.Transaction>().Add(_debitTransaction);
        await context.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<Paginated<TransactionSummary>> ExecuteQueryAsync(
        TransactionSummaryOrderOption orderBy = TransactionSummaryOrderOption.ReceivedDateTime,
        SortDirection sortDirection = SortDirection.Ascending,
        string? searchString = null,
        int pageIndex = 0,
        int pageSize = 10)
    {
        using var context = _fixture.CreateContext();
        var handler = new GetTransactionsHandler(context, _mapper);
        return await handler.Handle(
            new GetTransactionQuery(searchString ?? _token, pageIndex, pageSize, orderBy, sortDirection),
            CancellationToken.None);
    }

    [Fact]
    public async Task It_should_return_all_transactions()
    {
        var result = await ExecuteQueryAsync();

        result.Total.Should().Be(2);
        result.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task It_should_filter_by_counter_party_name()
    {
        var result = await ExecuteQueryAsync(searchString: $"acme-{_token}");

        result.Total.Should().Be(1);
        var transaction = result.Items.Should().ContainSingle().Subject;
        transaction.CounterPartyName.Should().Be($"Acme-{_token}");
        transaction.TransactionType.Should().Be(TransactionType.Credit);
    }

    [Fact]
    public async Task It_should_filter_by_description()
    {
        var result = await ExecuteQueryAsync(searchString: $"debit-{_token}");

        result.Total.Should().Be(1);
        result.Items.Should().ContainSingle().Which.CounterPartyName.Should().Be($"Zenux-{_token}");
    }

    [Fact]
    public async Task It_should_order_by_amount_ascending()
    {
        var result = await ExecuteQueryAsync(
            orderBy: TransactionSummaryOrderOption.Amount, sortDirection: SortDirection.Ascending);

        result.Items.Should().HaveCount(2);
        result.Items.ElementAt(0).CounterPartyName.Should().Be($"Acme-{_token}");
        result.Items.ElementAt(1).CounterPartyName.Should().Be($"Zenux-{_token}");
    }

    [Fact]
    public async Task It_should_order_by_amount_descending()
    {
        var result = await ExecuteQueryAsync(
            orderBy: TransactionSummaryOrderOption.Amount, sortDirection: SortDirection.Descending);

        result.Items.Should().HaveCount(2);
        result.Items.ElementAt(0).CounterPartyName.Should().Be($"Zenux-{_token}");
        result.Items.ElementAt(1).CounterPartyName.Should().Be($"Acme-{_token}");
    }

    [Fact]
    public async Task It_should_page_the_results()
    {
        var firstPage = await ExecuteQueryAsync(
            orderBy: TransactionSummaryOrderOption.Amount, pageIndex: 0, pageSize: 1);
        var secondPage = await ExecuteQueryAsync(
            orderBy: TransactionSummaryOrderOption.Amount, pageIndex: 1, pageSize: 1);

        firstPage.Total.Should().Be(2);
        firstPage.Items.Should().ContainSingle().Which.CounterPartyName.Should().Be($"Acme-{_token}");
        secondPage.Items.Should().ContainSingle().Which.CounterPartyName.Should().Be($"Zenux-{_token}");
    }

    [Fact]
    public async Task It_should_project_the_discriminator_and_transaction_type_amounts()
    {
        var result = await ExecuteQueryAsync();

        var credit = result.Items.Should().Contain(t => t.CounterPartyName == $"Acme-{_token}").Which;
        credit.TransactionType.Should().Be(TransactionType.Credit);
        credit.Amount.Should().Be(20m);
        credit.TransactionTypeAmounts.Should().ContainSingle(a =>
            a.TransactionType == Types.TransactionType.CreditBankCosts && a.Amount == 20m);

        var debit = result.Items.Should().Contain(t => t.CounterPartyName == $"Zenux-{_token}").Which;
        debit.TransactionType.Should().Be(TransactionType.Debit);
        debit.Amount.Should().Be(30m);
        debit.TransactionTypeAmounts.Should().ContainSingle(a =>
            a.TransactionType == Types.TransactionType.DebitMemberFee && a.Amount == 30m);
    }

    [Fact]
    public async Task It_should_return_the_detail_by_id()
    {
        using var context = _fixture.CreateContext();
        var handler = new GetTransactionByIdHandler(context, _mapper);
        var detail = await handler.Handle(
            new GetTransactionByIdQuery(_debitTransaction.Id), CancellationToken.None);

        detail.Id.Should().Be(_debitTransaction.Id);
        detail.CounterPartyName.Should().Be($"Zenux-{_token}");
        detail.Description.Should().Be($"Debit-{_token}");
        detail.TransactionType.Should().Be(TransactionType.Debit);
        detail.TransactionTypeAmounts.Should().ContainSingle(a =>
            a.TransactionType == Types.TransactionType.DebitMemberFee && a.Amount == 30m);
    }
}
