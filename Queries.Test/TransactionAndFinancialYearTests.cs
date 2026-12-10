using FluentAssertions;

using Domain;

using Queries.Enums;
using Queries.FinancialYears;
using Queries.Transactions.Handlers;

using Types;

using Xunit;

using TransactionType = Queries.Transactions.ViewModels.TransactionType;

namespace Queries.Test;

public class When_getting_financial_years : IDisposable
{
    private readonly TestHaSpManContext _dbContext = TestHaSpManContext.Create();
    private readonly GetFinancialYearsHandler _sut;
    private readonly Domain.FinancialYear _olderYear = new(new DateTimeOffset(new DateTime(2022, 9, 1)));
    private readonly Domain.FinancialYear _newerYear = new(new DateTimeOffset(new DateTime(2024, 9, 1)));

    public When_getting_financial_years()
    {
        _dbContext.FinancialYears.AddRange(_olderYear, _newerYear);
        _dbContext.SaveChanges();
        _sut = new GetFinancialYearsHandler(_dbContext);
    }

    public void Dispose() => _dbContext.Dispose();

    [Fact]
    public async Task It_should_return_all_financial_years_ordered_by_start_date_descending()
    {
        var result = await _sut.Handle(new GetFinancialYearsQuery(), CancellationToken.None);

        result.Should().HaveCount(2);
        result.First().Id.Should().Be(_newerYear.Id);
        result.Last().Id.Should().Be(_olderYear.Id);
    }

    [Fact]
    public async Task It_should_map_the_financial_years()
    {
        var result = await _sut.Handle(new GetFinancialYearsQuery(), CancellationToken.None);

        var newerYear = result.Should().ContainSingle(y => y.Id == _newerYear.Id).Subject;
        newerYear.StartDateTimeOffset.Should().Be(_newerYear.StartDate);
        newerYear.EndDateTimeOffset.Should().Be(_newerYear.EndDate);
        newerYear.IsClosed.Should().BeFalse();
        newerYear.Name.Should().Be("2024 - 2025");
    }
}

public class When_getting_transactions : IDisposable
{
    private readonly TestHaSpManContext _dbContext = TestHaSpManContext.Create();
    private readonly GetTransactionsHandler _sut;
    private readonly CreditTransaction _creditTransaction;
    private readonly DebitTransaction _debitTransaction;

    public When_getting_transactions()
    {
        var financialYear = new Domain.FinancialYear(new DateTimeOffset(new DateTime(2024, 9, 1)));
        _creditTransaction = new CreditTransaction(
            "ACME Corp", Guid.NewGuid(), 20m,
            new DateTimeOffset(new DateTime(2024, 10, 1)),
            "A credit description",
            new List<Domain.TransactionAttachment>(),
            null,
            new List<Domain.TransactionTypeAmount> { new(Types.TransactionType.CreditBankCosts, 20m) });
        _debitTransaction = new DebitTransaction(
            "Other Corp", Guid.NewGuid(), 15m,
            new DateTimeOffset(new DateTime(2024, 11, 1)),
            "A debit description",
            new List<Domain.TransactionAttachment>(),
            null,
            new List<Domain.TransactionTypeAmount> { new(Types.TransactionType.DebitDonation, 15m) });
        financialYear.AddTransaction(_creditTransaction);
        financialYear.AddTransaction(_debitTransaction);
        _dbContext.FinancialYears.Add(financialYear);
        _dbContext.SaveChanges();
        _sut = new GetTransactionsHandler(_dbContext, TestHaSpManContext.CreateMapper());
    }

    public void Dispose() => _dbContext.Dispose();

    private static GetTransactionQuery CreateQuery(
        string searchString = "",
        int pageIndex = 0,
        int pageSize = 10,
        TransactionSummaryOrderOption orderBy = TransactionSummaryOrderOption.From,
        SortDirection sortDirection = SortDirection.Ascending) =>
        new(searchString, pageIndex, pageSize, orderBy, sortDirection);

    [Fact]
    public async Task It_should_return_all_transactions_with_their_types()
    {
        var result = await _sut.Handle(CreateQuery(), CancellationToken.None);

        result.Total.Should().Be(2);
        result.Items.Should().HaveCount(2);
        result.Items.Should().ContainSingle(t =>
            t.Id == _creditTransaction.Id && t.TransactionType == TransactionType.Credit);
        result.Items.Should().ContainSingle(t =>
            t.Id == _debitTransaction.Id && t.TransactionType == TransactionType.Debit);
    }

    [Fact]
    public async Task It_should_filter_by_the_search_string_on_the_counterparty()
    {
        var result = await _sut.Handle(CreateQuery(searchString: "acme"), CancellationToken.None);

        result.Total.Should().Be(1);
        result.Items.Should().ContainSingle(t => t.Id == _creditTransaction.Id);
    }

    [Fact]
    public async Task It_should_filter_by_the_search_string_on_the_description()
    {
        var result = await _sut.Handle(CreateQuery(searchString: "debit description"), CancellationToken.None);

        result.Total.Should().Be(1);
        result.Items.Should().ContainSingle(t => t.Id == _debitTransaction.Id);
    }

    [Fact]
    public async Task It_should_paginate_the_results()
    {
        var firstPage = await _sut.Handle(CreateQuery(pageIndex: 0, pageSize: 1), CancellationToken.None);
        var secondPage = await _sut.Handle(CreateQuery(pageIndex: 1, pageSize: 1), CancellationToken.None);

        firstPage.Total.Should().Be(2);
        firstPage.Items.Should().HaveCount(1);
        secondPage.Items.Should().HaveCount(1);
        secondPage.Items.Should().NotIntersectWith(firstPage.Items!);
    }

    [Fact]
    public async Task It_should_order_by_counterparty_ascending()
    {
        var result = await _sut.Handle(
            CreateQuery(orderBy: TransactionSummaryOrderOption.From, sortDirection: SortDirection.Ascending),
            CancellationToken.None);

        result.Items.Should().BeInAscendingOrder(t => t.CounterPartyName);
    }

    [Fact]
    public async Task It_should_filter_by_the_search_string_on_the_amount()
    {
        var result = await _sut.Handle(CreateQuery(searchString: "20"), CancellationToken.None);

        result.Total.Should().Be(1);
        result.Items.Should().ContainSingle(t => t.Id == _creditTransaction.Id);
    }

    [Fact]
    public async Task It_should_filter_by_the_search_string_on_the_amount_fragment()
    {
        var result = await _sut.Handle(CreateQuery(searchString: "1"), CancellationToken.None);

        result.Total.Should().Be(1);
        result.Items.Should().ContainSingle(t => t.Id == _debitTransaction.Id);
    }

    [Fact]
    public async Task It_should_order_by_amount_ascending()
    {
        var result = await _sut.Handle(
            CreateQuery(orderBy: TransactionSummaryOrderOption.Amount, sortDirection: SortDirection.Ascending),
            CancellationToken.None);

        result.Items.Should().BeInAscendingOrder(t => t.Amount);
    }

    [Fact]
    public async Task It_should_order_by_amount_descending()
    {
        var result = await _sut.Handle(
            CreateQuery(orderBy: TransactionSummaryOrderOption.Amount, sortDirection: SortDirection.Descending),
            CancellationToken.None);

        result.Items.Should().BeInDescendingOrder(t => t.Amount);
    }

    [Fact]
    public async Task It_should_order_by_received_date_time_ascending()
    {
        var result = await _sut.Handle(
            CreateQuery(orderBy: TransactionSummaryOrderOption.ReceivedDateTime, sortDirection: SortDirection.Ascending),
            CancellationToken.None);

        result.Items.Should().BeInAscendingOrder(t => t.ReceivedDateTime);
    }

    [Fact]
    public async Task It_should_order_by_received_date_time_descending()
    {
        var result = await _sut.Handle(
            CreateQuery(orderBy: TransactionSummaryOrderOption.ReceivedDateTime, sortDirection: SortDirection.Descending),
            CancellationToken.None);

        result.Items.Should().BeInDescendingOrder(t => t.ReceivedDateTime);
    }
}

public class When_getting_read_only_transactions : IDisposable
{
    private readonly TestHaSpManContext _dbContext = TestHaSpManContext.Create();
    private readonly GetTransactionsHandler _sut;
    private readonly CreditTransaction _readOnlyTransaction;
    private readonly CreditTransaction _editableTransaction;

    public When_getting_read_only_transactions()
    {
        var financialYear = new Domain.FinancialYear(new DateTimeOffset(new DateTime(2024, 9, 1)));
        _readOnlyTransaction = new CreditTransaction(
            "ACME Corp", Guid.NewGuid(), 20m,
            new DateTimeOffset(new DateTime(2024, 10, 1)),
            "A closed year transaction",
            new List<Domain.TransactionAttachment>(),
            null,
            new List<Domain.TransactionTypeAmount> { new(Types.TransactionType.CreditBankCosts, 20m) });
        _readOnlyTransaction.SetAsReadOnly();
        _editableTransaction = new CreditTransaction(
            "Other Corp", Guid.NewGuid(), 15m,
            new DateTimeOffset(new DateTime(2024, 11, 1)),
            "An open year transaction",
            new List<Domain.TransactionAttachment>(),
            null,
            new List<Domain.TransactionTypeAmount> { new(Types.TransactionType.CreditFixedCosts, 15m) });
        financialYear.AddTransaction(_readOnlyTransaction);
        financialYear.AddTransaction(_editableTransaction);
        _dbContext.FinancialYears.Add(financialYear);
        _dbContext.SaveChanges();
        _sut = new GetTransactionsHandler(_dbContext, TestHaSpManContext.CreateMapper());
    }

    public void Dispose() => _dbContext.Dispose();

    [Fact]
    public async Task It_should_map_the_read_only_flag()
    {
        var result = await _sut.Handle(
            new GetTransactionQuery(string.Empty, 0, 10, TransactionSummaryOrderOption.Amount, SortDirection.Ascending),
            CancellationToken.None);

        result.Total.Should().Be(2);
        result.Items.Should().ContainSingle(t => t.Id == _readOnlyTransaction.Id && t.ReadOnly);
        result.Items.Should().ContainSingle(t => t.Id == _editableTransaction.Id && !t.ReadOnly);
    }
}

public class When_getting_a_transaction_by_id : IDisposable
{
    private readonly TestHaSpManContext _dbContext = TestHaSpManContext.Create();
    private readonly GetTransactionByIdHandler _sut;
    private readonly CreditTransaction _transaction;

    public When_getting_a_transaction_by_id()
    {
        var financialYear = new Domain.FinancialYear(new DateTimeOffset(new DateTime(2024, 9, 1)));
        _transaction = new CreditTransaction(
            "ACME Corp", Guid.NewGuid(), 20m,
            new DateTimeOffset(new DateTime(2024, 10, 1)),
            "A description",
            new List<Domain.TransactionAttachment> { new(Guid.NewGuid(), "invoice.pdf") },
            Guid.NewGuid(),
            new List<Domain.TransactionTypeAmount> { new(Types.TransactionType.CreditBankCosts, 20m) });
        financialYear.AddTransaction(_transaction);
        _dbContext.FinancialYears.Add(financialYear);
        _dbContext.SaveChanges();
        _sut = new GetTransactionByIdHandler(_dbContext, TestHaSpManContext.CreateMapper());
    }

    public void Dispose() => _dbContext.Dispose();

    [Fact]
    public async Task It_should_return_the_transaction_detail()
    {
        var result = await _sut.Handle(
            new GetTransactionByIdQuery(_transaction.Id), CancellationToken.None);

        result.Id.Should().Be(_transaction.Id);
        result.CounterPartyName.Should().Be("ACME Corp");
        result.MemberId.Should().Be(_transaction.MemberId);
        result.Amount.Should().Be(20m);
        result.Description.Should().Be("A description");
        result.TransactionType.Should().Be(TransactionType.Credit);
        result.TransactionTypeAmounts.Should().ContainSingle(a =>
            a.TransactionType == Types.TransactionType.CreditBankCosts && a.Amount == 20m);
        result.TransactionAttachments.Should().ContainSingle(a => a.Name == "invoice.pdf");
    }

    [Fact]
    public async Task It_should_throw_when_the_transaction_does_not_exist()
    {
        var action = () => _sut.Handle(
            new GetTransactionByIdQuery(Guid.NewGuid()), CancellationToken.None);

        await action.Should().ThrowAsync<InvalidOperationException>();
    }
}
