using Commands.Handlers.Transaction.AddAttachments;
using Commands.Handlers.Transaction.EditTransaction;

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

internal static class SqlServerFixtureExtensions
{
    public static async Task<Domain.FinancialYear> SeedYearWithTransactionAsync(
        this SqlServerFixture fixture, Domain.FinancialYear year, Domain.Transaction transaction)
    {
        year.AddTransaction(transaction);

        using var context = fixture.CreateContext();
        context.FinancialYears.Add(year);
        context.Set<Domain.Transaction>().Add(transaction);
        await context.SaveChangesAsync();
        return year;
    }
}

[Collection(nameof(SqlServerCollection))]
public class When_editing_a_transaction_within_the_same_financial_year : IAsyncLifetime
{
    private readonly SqlServerFixture _fixture;
    private readonly Mock<IMediator> _mediatorMock = new();
    private readonly Domain.FinancialYear _year = new(new DateTimeOffset(new DateTime(2023, 9, 1)));
    private readonly CreditTransaction _transaction = new(
        "ACME Corp", Guid.NewGuid(), 10m,
        new DateTimeOffset(new DateTime(2023, 10, 1)),
        "A description",
        new List<TransactionAttachment>(),
        null,
        new List<TransactionTypeAmount> { new(TransactionType.CreditBankCosts, 10m) });

    public When_editing_a_transaction_within_the_same_financial_year(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync() =>
        _fixture.SeedYearWithTransactionAsync(_year, _transaction);

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task It_should_persist_the_changes()
    {
        var newReceivedDateTime = new DateTimeOffset(new DateTime(2023, 11, 15));
        var memberId = Guid.NewGuid();
        var bankAccountId = Guid.NewGuid();
        var command = new EditTransactionCommand(
            _transaction.Id,
            "New counter party",
            memberId,
            bankAccountId,
            newReceivedDateTime,
            "A new description",
            new List<TransactionTypeAmount>
            {
                new(TransactionType.CreditBankCosts, 12m),
                new(TransactionType.CreditFixedCosts, 3m)
            },
            new List<AttachmentFile>(),
            FinancialYearId: _year.Id);

        using (var context = _fixture.CreateContext())
        {
            var handler = new EditTransactionHandler(
                new FinancialYearRepository(context), _mediatorMock.Object);
            await handler.Handle(command, CancellationToken.None);
        }

        using var verificationContext = _fixture.CreateContext();
        var verificationYear = await verificationContext.FinancialYears
            .Include(y => y.Transactions)
            .SingleAsync(y => y.Id == _year.Id);
        var transaction = verificationYear.Transactions.Should().ContainSingle().Subject;
        transaction.CounterPartyName.Should().Be("New counter party");
        transaction.MemberId.Should().Be(memberId);
        transaction.BankAccountId.Should().Be(bankAccountId);
        transaction.ReceivedDateTime.Should().Be(newReceivedDateTime);
        transaction.Description.Should().Be("A new description");
        transaction.Amount.Should().Be(15m);
        transaction.TransactionTypeAmounts.Should().HaveCount(2)
            .And.Contain(a => a.TransactionType == TransactionType.CreditBankCosts && a.Amount == 12m)
            .And.Contain(a => a.TransactionType == TransactionType.CreditFixedCosts && a.Amount == 3m);
    }
}

[Collection(nameof(SqlServerCollection))]
public class When_moving_a_transaction_to_another_financial_year : IAsyncLifetime
{
    private readonly SqlServerFixture _fixture;
    private readonly Mock<IMediator> _mediatorMock = new();
    private readonly Domain.FinancialYear _oldYear = new(new DateTimeOffset(new DateTime(2023, 9, 1)));
    private readonly CreditTransaction _transaction = new(
        "ACME Corp", Guid.NewGuid(), 10m,
        new DateTimeOffset(new DateTime(2023, 10, 1)),
        "A description",
        new List<TransactionAttachment>(),
        null,
        new List<TransactionTypeAmount> { new(TransactionType.CreditBankCosts, 10m) });

    public When_moving_a_transaction_to_another_financial_year(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync() =>
        _fixture.SeedYearWithTransactionAsync(_oldYear, _transaction);

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task It_should_move_the_transaction_and_persist_the_changes()
    {
        var targetYear = new Domain.FinancialYear(new DateTimeOffset(new DateTime(2024, 9, 1)));
        using (var context = _fixture.CreateContext())
        {
            context.FinancialYears.Add(targetYear);
            await context.SaveChangesAsync();
        }

        var newReceivedDateTime = new DateTimeOffset(new DateTime(2024, 12, 1));
        var command = new EditTransactionCommand(
            _transaction.Id,
            "Moved counter party",
            null,
            Guid.NewGuid(),
            newReceivedDateTime,
            "Moved description",
            new List<TransactionTypeAmount> { new(TransactionType.CreditBankCosts, 10m) },
            new List<AttachmentFile>(),
            FinancialYearId: targetYear.Id);

        using (var context = _fixture.CreateContext())
        {
            var handler = new EditTransactionHandler(
                new FinancialYearRepository(context), _mediatorMock.Object);
            await handler.Handle(command, CancellationToken.None);
        }

        using var verificationContext = _fixture.CreateContext();
        var oldYear = await verificationContext.FinancialYears
            .Include(y => y.Transactions)
            .SingleAsync(y => y.Id == _oldYear.Id);
        var newYear = await verificationContext.FinancialYears
            .Include(y => y.Transactions)
            .SingleAsync(y => y.Id == targetYear.Id);

        oldYear.Transactions.Should().BeEmpty();
        var movedTransaction = newYear.Transactions.Should().ContainSingle().Subject;
        movedTransaction.Id.Should().Be(_transaction.Id);
        movedTransaction.CounterPartyName.Should().Be("Moved counter party");
        movedTransaction.ReceivedDateTime.Should().Be(newReceivedDateTime);
        movedTransaction.Description.Should().Be("Moved description");
    }
}

[Collection(nameof(SqlServerCollection))]
public class When_adding_attachments_to_a_transaction : IAsyncLifetime
{
    private readonly SqlServerFixture _fixture;
    private readonly Mock<IAttachmentStorage> _attachmentStorageMock = new();
    private readonly string _tempFilePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.pdf");
    private readonly byte[] _fileContents = { 1, 2, 3, 4, 5, 6 };
    private readonly Domain.FinancialYear _year = new(new DateTimeOffset(new DateTime(2024, 9, 1)));
    private readonly CreditTransaction _transaction = new(
        "ACME Corp", Guid.NewGuid(), 10m, DateTimeOffset.Now.AddDays(-1),
        "A description", new List<TransactionAttachment>(), null,
        new List<TransactionTypeAmount> { new(TransactionType.CreditBankCosts, 10m) });

    public When_adding_attachments_to_a_transaction(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync()
    {
        File.WriteAllBytes(_tempFilePath, _fileContents);
        return _fixture.SeedYearWithTransactionAsync(_year, _transaction);
    }

    public Task DisposeAsync()
    {
        File.Delete(_tempFilePath);
        return Task.CompletedTask;
    }

    [Fact]
    public async Task It_should_persist_the_attachment_and_store_the_file()
    {
        var command = new AddAttachmentsCommand(
            _transaction.Id,
            new List<AttachmentFile> { new("invoice.pdf", "application/pdf", _tempFilePath) });

        using (var context = _fixture.CreateContext())
        {
            var handler = new AddAttachmentsHandler(
                new FinancialYearRepository(context), _attachmentStorageMock.Object);
            await handler.Handle(command, CancellationToken.None);
        }

        _attachmentStorageMock.Verify(x =>
            x.AddAsync(
                It.Is<string>(p => p.EndsWith("invoice.pdf")),
                "application/pdf",
                _fileContents,
                It.IsAny<CancellationToken>()), Times.Once);

        using var verificationContext = _fixture.CreateContext();
        var verificationYear = await verificationContext.FinancialYears
            .Include(y => y.Transactions)
            .SingleAsync(y => y.Id == _year.Id);
        var transaction = verificationYear.Transactions.Should().ContainSingle().Subject;
        transaction.Attachments.Should().ContainSingle(a =>
            a.Name == "invoice.pdf"
            && a.FullPath == Path.Combine(_transaction.Id.ToString(), "invoice.pdf"));
    }
}
