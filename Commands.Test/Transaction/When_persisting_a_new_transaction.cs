using Commands.Handlers.Transaction.AddCreditTransaction;
using Commands.Handlers.Transaction.AddDebitTransaction;

using Domain;

using FluentAssertions;

using MediatR;

using Microsoft.EntityFrameworkCore;

using Moq;

using Persistence.Repositories;

using Types;

using Xunit;

namespace Commands.Test.Transaction;

/// <summary>
/// These tests run the add handlers against the real FinancialYearRepository on
/// the EF InMemory provider. They guard against a regression where a newly
/// created transaction (which has a client-generated key) is tracked as an
/// *existing* entity when it is attached through the financial year: EF would
/// then never insert the transaction row while still inserting its owned
/// transaction type amounts, which fails with a foreign key constraint
/// violation on SQL Server.
/// </summary>
public class When_persisting_a_new_transaction
{
    private readonly Mock<IMediator> _mediatorMock = new();
    private readonly string _databaseName = Guid.NewGuid().ToString();

    private TestHaSpManContext CreateContext()
    {
        var context = TestHaSpManContext.Create(_databaseName);
        context.FinancialYears.Add(new Domain.FinancialYear(new DateTimeOffset(new DateTime(2024, 9, 1))));
        context.SaveChanges();
        return context;
    }

    private static AddDebitTransactionCommand CreateDebitCommand(Guid financialYearId) => new(
        CounterPartyName: "ACME Corp",
        BankAccountId: Guid.NewGuid(),
        ReceivedDateTime: DateTimeOffset.Now.AddDays(-1),
        Description: "A description",
        MemberId: null,
        TransactionTypeAmounts: new List<Domain.TransactionTypeAmount>
        {
            new(TransactionType.DebitDonation, 10m),
            new(TransactionType.DebitRefund, 5m)
        },
        NewAttachmentFiles: new List<Commands.Handlers.AttachmentFile>(),
        FinancialYearId: financialYearId);

    private static AddCreditTransactionCommand CreateCreditCommand(Guid financialYearId) => new(
        CounterPartyName: "ACME Corp",
        BankAccountId: Guid.NewGuid(),
        ReceivedDateTime: DateTimeOffset.Now.AddDays(-1),
        Description: "A description",
        MemberId: null,
        TransactionTypeAmounts: new List<Domain.TransactionTypeAmount>
        {
            new(TransactionType.CreditBankCosts, 12.5m)
        },
        NewAttachmentFiles: new List<Commands.Handlers.AttachmentFile>(),
        FinancialYearId: financialYearId);

    [Fact]
    public async Task It_should_persist_a_new_debit_transaction_and_its_type_amounts()
    {
        using var context = CreateContext();
        var financialYear = context.FinancialYears.AsNoTracking().Single();
        var handler = new AddDebitTransactionHandler(
            new FinancialYearRepository(context), _mediatorMock.Object);

        var result = await handler.Handle(CreateDebitCommand(financialYear.Id), CancellationToken.None);

        using var verificationContext = TestHaSpManContext.Create(_databaseName);
        var verificationYear = verificationContext.FinancialYears
            .Include(y => y.Transactions)
            .Single(y => y.Id == financialYear.Id);
        var transaction = verificationYear.Transactions.Should().ContainSingle().Subject;
        transaction.Should().BeOfType<DebitTransaction>();
        transaction.Id.Should().Be(result);
        transaction.Amount.Should().Be(15m);
        transaction.TransactionTypeAmounts.Should().HaveCount(2)
            .And.Contain(a => a.TransactionType == TransactionType.DebitDonation && a.Amount == 10m)
            .And.Contain(a => a.TransactionType == TransactionType.DebitRefund && a.Amount == 5m);
    }

    [Fact]
    public async Task It_should_persist_a_new_credit_transaction_and_its_type_amounts()
    {
        using var context = CreateContext();
        var financialYear = context.FinancialYears.AsNoTracking().Single();
        var handler = new AddCreditTransactionHandler(
            new FinancialYearRepository(context), _mediatorMock.Object);

        var result = await handler.Handle(CreateCreditCommand(financialYear.Id), CancellationToken.None);

        using var verificationContext = TestHaSpManContext.Create(_databaseName);
        var verificationYear = verificationContext.FinancialYears
            .Include(y => y.Transactions)
            .Single(y => y.Id == financialYear.Id);
        var transaction = verificationYear.Transactions.Should().ContainSingle().Subject;
        transaction.Should().BeOfType<CreditTransaction>();
        transaction.Id.Should().Be(result);
        transaction.Amount.Should().Be(12.5m);
        transaction.TransactionTypeAmounts.Should().ContainSingle(a =>
            a.TransactionType == TransactionType.CreditBankCosts && a.Amount == 12.5m);
    }
}
