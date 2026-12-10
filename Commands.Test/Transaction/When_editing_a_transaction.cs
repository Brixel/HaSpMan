using Commands.Handlers.Transaction.AddAttachments;
using Commands.Handlers.Transaction.EditTransaction;

using Domain;
using Domain.Interfaces;

using AttachmentFile = Commands.Handlers.AttachmentFile;

using FluentAssertions;

using MediatR;

using Moq;

using Types;

using Xunit;

namespace Commands.Test.Transaction;

public class When_editing_a_transaction
{
    private readonly Mock<IFinancialYearRepository> _financialYearRepositoryMock = new();
    private readonly Mock<IMediator> _mediatorMock = new();
    private readonly EditTransactionHandler _sut;

    // A financial year that lies entirely in the past, so any recent
    // received date time falls outside of it.
    private readonly Domain.FinancialYear _oldFinancialYear =
        new(new DateTimeOffset(new DateTime(DateTime.Now.Year - 2, 9, 1)));
    private readonly CreditTransaction _transaction;

    public When_editing_a_transaction()
    {
        _sut = new EditTransactionHandler(_financialYearRepositoryMock.Object, _mediatorMock.Object);
        _transaction = new CreditTransaction(
            "ACME Corp", Guid.NewGuid(), 10m,
            _oldFinancialYear.StartDate.AddDays(10),
            "A description",
            new List<Domain.TransactionAttachment>(),
            null,
            new List<Domain.TransactionTypeAmount> { new(TransactionType.DebitDonation, 10m) });
        _oldFinancialYear.AddTransaction(_transaction);
    }

    private EditTransactionCommand CreateCommand(DateTimeOffset receivedDateTime) => new(
        Id: _transaction.Id,
        CounterPartyName: "New counter party",
        MemberId: Guid.NewGuid(),
        BankAccountId: Guid.NewGuid(),
        ReceivedDateTime: receivedDateTime,
        Description: "A new description",
        TransactionTypeAmounts: new List<Domain.TransactionTypeAmount>
        {
            new(TransactionType.DebitDonation, 12m),
            new(TransactionType.DebitRefund, 3m)
        },
        NewAttachmentFiles: new List<AttachmentFile> { new("invoice.pdf", "application/pdf", "/tmp/invoice.pdf") },
        FinancialYearId: Guid.NewGuid());

    [Fact]
    public async Task It_should_throw_when_no_financial_year_contains_the_transaction()
    {
        var command = CreateCommand(DateTimeOffset.Now.AddDays(-1));

        var action = () => _sut.Handle(command, CancellationToken.None);

        (await action.Should().ThrowAsync<ArgumentException>())
            .WithMessage($"No transaction found for Id {command.Id}*");
    }

    [Fact]
    public async Task It_should_change_the_transaction_within_the_same_financial_year()
    {
        _financialYearRepositoryMock
            .Setup(x => x.GetFinancialYearByTransactionId(_transaction.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_oldFinancialYear);
        var receivedDateTime = _oldFinancialYear.StartDate.AddDays(20);
        var command = CreateCommand(receivedDateTime);

        await _sut.Handle(command, CancellationToken.None);

        _transaction.CounterPartyName.Should().Be("New counter party");
        _transaction.MemberId.Should().Be(command.MemberId);
        _transaction.BankAccountId.Should().Be(command.BankAccountId);
        _transaction.ReceivedDateTime.Should().Be(receivedDateTime);
        _transaction.Description.Should().Be("A new description");
        _transaction.Amount.Should().Be(15m);
        _transaction.TransactionTypeAmounts.Should().BeEquivalentTo(command.TransactionTypeAmounts);
        _oldFinancialYear.Transactions.Should().Contain(_transaction);
        _financialYearRepositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mediatorMock.Verify(x =>
            x.Send(It.Is<AddAttachmentsCommand>(c => c.TransactionId == command.Id),
                It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task It_should_move_the_transaction_to_another_financial_year_when_the_received_date_is_outside()
    {
        var matchingFinancialYear = new Domain.FinancialYear(
            new DateTimeOffset(new DateTime(DateTime.Now.Year - 1, 9, 1)));
        _financialYearRepositoryMock
            .Setup(x => x.GetFinancialYearByTransactionId(_transaction.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_oldFinancialYear);
        _financialYearRepositoryMock
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(matchingFinancialYear);
        var command = CreateCommand(DateTimeOffset.Now.AddDays(-1));

        await _sut.Handle(command, CancellationToken.None);

        _oldFinancialYear.Transactions.Should().NotContain(_transaction);
        matchingFinancialYear.Transactions.Should().Contain(_transaction);
        _transaction.CounterPartyName.Should().Be("New counter party");
        _transaction.ReceivedDateTime.Should().Be(command.ReceivedDateTime);
        _transaction.Amount.Should().Be(15m);
        _financialYearRepositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task It_should_throw_when_the_target_financial_year_is_not_found_while_moving()
    {
        _financialYearRepositoryMock
            .Setup(x => x.GetFinancialYearByTransactionId(_transaction.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_oldFinancialYear);
        var command = CreateCommand(DateTimeOffset.Now.AddDays(-1));

        var action = () => _sut.Handle(command, CancellationToken.None);

        (await action.Should().ThrowAsync<Exception>())
            .WithMessage("Could not get financial year specified in AddTransaction command");
        _oldFinancialYear.Transactions.Should().Contain(_transaction);
    }
}
