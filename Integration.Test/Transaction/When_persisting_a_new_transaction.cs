using Commands.Handlers.Transaction.AddAttachments;
using Commands.Handlers.Transaction.AddCreditTransaction;
using Commands.Handlers.Transaction.AddDebitTransaction;

using Domain;
using Domain.Interfaces;

using FluentAssertions;

using MediatR;

using Microsoft.EntityFrameworkCore;

using Moq;

using Persistence.Repositories;

using Types;

using Xunit;

using AttachmentFile = Commands.Handlers.AttachmentFile;

namespace Integration.Test.Transaction;

/// <summary>
/// These tests reproduce the production failure where the INSERT of a new
/// transaction's owned TransactionTypeAmounts conflicted with
/// FK_Transaction_TransactionTypeAmounts_Transactions_TransactionId: the
/// transaction entity was never inserted because it was discovered by fixup
/// with a client-set key. They only pass with the repository-based
/// AddTransaction flow.
/// </summary>
[Collection(nameof(SqlServerCollection))]
public class When_persisting_a_new_transaction
{
    private readonly SqlServerFixture _fixture;

    public When_persisting_a_new_transaction(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    private async Task<Domain.FinancialYear> SeedYearAsync()
    {
        var year = new Domain.FinancialYear(new DateTimeOffset(new DateTime(2024, 9, 1)));
        using var context = _fixture.CreateContext();
        context.FinancialYears.Add(year);
        await context.SaveChangesAsync();
        return year;
    }

    private static Mock<IMediator> CreateMediatorMock()
    {
        var mediatorMock = new Mock<IMediator>();
        mediatorMock
            .Setup(m => m.Send(It.IsAny<AddAttachmentsCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Unit.Value);
        return mediatorMock;
    }

    private async Task<Domain.FinancialYear> GetYearWithTransactionsAsync(Guid yearId)
    {
        using var verificationContext = _fixture.CreateContext();
        return await verificationContext.FinancialYears
            .Include(y => y.Transactions)
            .SingleAsync(y => y.Id == yearId);
    }

    [Fact]
    public async Task It_should_persist_a_new_debit_transaction()
    {
        var year = await SeedYearAsync();
        var command = new AddDebitTransactionCommand(
            "Zenux BV",
            Guid.NewGuid(),
            new DateTimeOffset(new DateTime(2024, 10, 15)),
            "A debit description",
            null,
            new List<TransactionTypeAmount>
            {
                new(TransactionType.DebitMemberFee, 20m),
                new(TransactionType.DebitWorkshopFee, 5m)
            },
            new List<AttachmentFile>(),
            year.Id);

        Guid transactionId;
        using (var context = _fixture.CreateContext())
        {
            var handler = new AddDebitTransactionHandler(
                new FinancialYearRepository(context), CreateMediatorMock().Object);
            transactionId = await handler.Handle(command, CancellationToken.None);
        }

        var verificationYear = await GetYearWithTransactionsAsync(year.Id);
        var transaction = verificationYear.Transactions.Should().ContainSingle().Subject;
        transaction.Id.Should().Be(transactionId);
        transaction.CounterPartyName.Should().Be("Zenux BV");
        transaction.Amount.Should().Be(25m);
        transaction.Should().BeOfType<DebitTransaction>();
        transaction.TransactionTypeAmounts.Should().HaveCount(2)
            .And.Contain(a => a.TransactionType == TransactionType.DebitMemberFee && a.Amount == 20m)
            .And.Contain(a => a.TransactionType == TransactionType.DebitWorkshopFee && a.Amount == 5m);
    }

    [Fact]
    public async Task It_should_persist_a_new_credit_transaction()
    {
        var year = await SeedYearAsync();
        var command = new AddCreditTransactionCommand(
            "ACME Corp",
            Guid.NewGuid(),
            new DateTimeOffset(new DateTime(2024, 11, 20)),
            "A credit description",
            Guid.NewGuid(),
            new List<TransactionTypeAmount> { new(TransactionType.CreditBankCosts, 15m) },
            new List<AttachmentFile>(),
            year.Id);

        Guid transactionId;
        using (var context = _fixture.CreateContext())
        {
            var handler = new AddCreditTransactionHandler(
                new FinancialYearRepository(context), CreateMediatorMock().Object);
            transactionId = await handler.Handle(command, CancellationToken.None);
        }

        var verificationYear = await GetYearWithTransactionsAsync(year.Id);
        var transaction = verificationYear.Transactions.Should().ContainSingle().Subject;
        transaction.Id.Should().Be(transactionId);
        transaction.CounterPartyName.Should().Be("ACME Corp");
        transaction.Amount.Should().Be(15m);
        transaction.Should().BeOfType<CreditTransaction>();
        transaction.TransactionTypeAmounts.Should().ContainSingle(a =>
            a.TransactionType == TransactionType.CreditBankCosts && a.Amount == 15m);
    }

    [Fact]
    public async Task It_should_forward_new_attachments_to_the_add_attachments_command()
    {
        var year = await SeedYearAsync();
        var mediatorMock = CreateMediatorMock();
        var command = new AddDebitTransactionCommand(
            "Zenux BV",
            Guid.NewGuid(),
            new DateTimeOffset(new DateTime(2024, 12, 5)),
            "A debit description",
            null,
            new List<TransactionTypeAmount> { new(TransactionType.DebitMemberFee, 10m) },
            new List<AttachmentFile>(),
            year.Id);

        using var context = _fixture.CreateContext();
        var handler = new AddDebitTransactionHandler(
            new FinancialYearRepository(context), mediatorMock.Object);
        var transactionId = await handler.Handle(command, CancellationToken.None);

        mediatorMock.Verify(m => m.Send(
            It.Is<AddAttachmentsCommand>(c => c.TransactionId == transactionId),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
