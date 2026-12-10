using Commands.Handlers.Transaction.AddAttachments;
using Commands.Handlers.Transaction.AddCreditTransaction;
using Commands.Handlers.Transaction.AddDebitTransaction;

using Domain;

using AttachmentFile = Commands.Handlers.AttachmentFile;

using Domain.Interfaces;

using FluentAssertions;

using MediatR;

using Moq;

using Types;

using Xunit;

namespace Commands.Test.Transaction;

public class When_adding_a_credit_transaction
{
    private readonly Mock<IFinancialYearRepository> _financialYearRepositoryMock = new();
    private readonly Mock<IMediator> _mediatorMock = new();
    private readonly AddCreditTransactionHandler _sut;
    private readonly Domain.FinancialYear _financialYear = new(new DateTimeOffset(new DateTime(2024, 9, 1)));

    public When_adding_a_credit_transaction()
    {
        _sut = new AddCreditTransactionHandler(_financialYearRepositoryMock.Object, _mediatorMock.Object);
        _financialYearRepositoryMock
            .Setup(x => x.AddTransaction(It.IsAny<Domain.FinancialYear>(), It.IsAny<Domain.Transaction>()))
            .Callback<Domain.FinancialYear, Domain.Transaction>((year, transaction) => year.AddTransaction(transaction));
    }

    private AddCreditTransactionCommand CreateCommand() => new(
        CounterPartyName: "ACME Corp",
        BankAccountId: Guid.NewGuid(),
        ReceivedDateTime: DateTimeOffset.Now.AddDays(-1),
        Description: "A description",
        MemberId: null,
        TransactionTypeAmounts: new List<Domain.TransactionTypeAmount>
        {
            new(TransactionType.CreditBankCosts, 10m),
            new(TransactionType.CreditFixedCosts, 5.5m)
        },
        NewAttachmentFiles: new List<AttachmentFile> { new("invoice.pdf", "application/pdf", "/tmp/invoice.pdf") },
        FinancialYearId: _financialYear.Id);

    [Fact]
    public async Task It_should_add_the_transaction_to_the_financial_year()
    {
        _financialYearRepositoryMock
            .Setup(x => x.GetByIdAsync(_financialYear.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_financialYear);
        var command = CreateCommand();

        var result = await _sut.Handle(command, CancellationToken.None);

        var transaction = _financialYear.Transactions.Should().ContainSingle().Subject;
        result.Should().Be(transaction.Id);
        transaction.Should().BeOfType<CreditTransaction>();
        transaction.CounterPartyName.Should().Be("ACME Corp");
        transaction.BankAccountId.Should().Be(command.BankAccountId);
        transaction.ReceivedDateTime.Should().Be(command.ReceivedDateTime);
        transaction.Description.Should().Be("A description");
        transaction.Amount.Should().Be(15.5m);
        transaction.TransactionTypeAmounts.Should().BeEquivalentTo(command.TransactionTypeAmounts);
        _financialYearRepositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task It_should_send_an_add_attachments_command_for_the_new_transaction()
    {
        _financialYearRepositoryMock
            .Setup(x => x.GetByIdAsync(_financialYear.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_financialYear);
        var command = CreateCommand();

        var result = await _sut.Handle(command, CancellationToken.None);

        _mediatorMock.Verify(x =>
            x.Send(It.Is<AddAttachmentsCommand>(c =>
                c.TransactionId == result
                && c.Attachments == command.NewAttachmentFiles),
                It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task It_should_throw_when_the_financial_year_is_not_found()
    {
        var command = CreateCommand();

        var action = () => _sut.Handle(command, CancellationToken.None);

        (await action.Should().ThrowAsync<Exception>())
            .WithMessage("Could not get financial year specified in AddTransaction command");
    }
}

public class When_adding_a_debit_transaction
{
    private readonly Mock<IFinancialYearRepository> _financialYearRepositoryMock = new();
    private readonly Mock<IMediator> _mediatorMock = new();
    private readonly AddDebitTransactionHandler _sut;
    private readonly Domain.FinancialYear _financialYear = new(new DateTimeOffset(new DateTime(2024, 9, 1)));

    public When_adding_a_debit_transaction()
    {
        _sut = new AddDebitTransactionHandler(_financialYearRepositoryMock.Object, _mediatorMock.Object);
        _financialYearRepositoryMock
            .Setup(x => x.AddTransaction(It.IsAny<Domain.FinancialYear>(), It.IsAny<Domain.Transaction>()))
            .Callback<Domain.FinancialYear, Domain.Transaction>((year, transaction) => year.AddTransaction(transaction));
    }

    [Fact]
    public async Task It_should_add_the_transaction_to_the_financial_year()
    {
        _financialYearRepositoryMock
            .Setup(x => x.GetByIdAsync(_financialYear.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_financialYear);
        var command = new AddDebitTransactionCommand(
            CounterPartyName: "ACME Corp",
            BankAccountId: Guid.NewGuid(),
            ReceivedDateTime: DateTimeOffset.Now.AddDays(-1),
            Description: "A description",
            MemberId: Guid.NewGuid(),
            TransactionTypeAmounts: new List<Domain.TransactionTypeAmount>
            {
                new(TransactionType.DebitDonation, 25m)
            },
            NewAttachmentFiles: new List<AttachmentFile>(),
            FinancialYearId: _financialYear.Id);

        var result = await _sut.Handle(command, CancellationToken.None);

        var transaction = _financialYear.Transactions.Should().ContainSingle().Subject;
        result.Should().Be(transaction.Id);
        transaction.Should().BeOfType<DebitTransaction>();
        transaction.MemberId.Should().Be(command.MemberId);
        transaction.Amount.Should().Be(25m);
        _financialYearRepositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mediatorMock.Verify(x =>
            x.Send(It.Is<AddAttachmentsCommand>(c => c.TransactionId == result),
                It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task It_should_throw_when_the_financial_year_is_not_found()
    {
        var command = new AddDebitTransactionCommand(
            "ACME Corp", Guid.NewGuid(), DateTimeOffset.Now.AddDays(-1),
            "A description", null,
            new List<Domain.TransactionTypeAmount> { new(TransactionType.DebitDonation, 25m) },
            new List<AttachmentFile>(), Guid.NewGuid());

        var action = () => _sut.Handle(command, CancellationToken.None);

        (await action.Should().ThrowAsync<Exception>())
            .WithMessage("Could not get financial year specified in AddTransaction command");
    }
}
