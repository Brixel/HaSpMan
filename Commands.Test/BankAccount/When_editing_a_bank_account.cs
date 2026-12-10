using Commands.Handlers.BankAccount.AddBankAccount;
using Commands.Handlers.BankAccount.EditBankAccount;

using Domain.Interfaces;

using FluentAssertions;

using Moq;

using Xunit;

namespace Commands.Test.BankAccount;

public class When_adding_a_bank_account
{
    private readonly Mock<IBankAccountRepository> _bankAccountRepositoryMock = new();
    private readonly AddBankAccountHandler _sut;

    public When_adding_a_bank_account()
    {
        _sut = new AddBankAccountHandler(_bankAccountRepositoryMock.Object);
    }

    [Fact]
    public async Task It_should_add_the_bank_account_and_return_its_id()
    {
        var command = new AddBankAccountCommand("Main account", "BE1234567890", "admin");

        var result = await _sut.Handle(command, CancellationToken.None);

        result.Should().NotBeEmpty();
        _bankAccountRepositoryMock.Verify(x =>
            x.Add(It.Is<Domain.BankAccount>(b =>
                b.Name == "Main account"
                && b.AccountNumber == "BE1234567890"
                && b.AuditEvents.Any(e => e.Description == "Created bankaccount"))));
        _bankAccountRepositoryMock.Verify(x => x.SaveAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task It_should_throw_when_the_name_is_empty()
    {
        var command = new AddBankAccountCommand("", "BE1234567890", "admin");

        var action = () => _sut.Handle(command, CancellationToken.None);

        await action.Should().ThrowAsync<ArgumentException>();
        _bankAccountRepositoryMock.Verify(x => x.Add(It.IsAny<Domain.BankAccount>()), Times.Never);
    }
}

public class When_editing_a_bank_account
{
    private readonly Mock<IBankAccountRepository> _bankAccountRepositoryMock = new();
    private readonly EditBankAccountHandler _sut;
    private readonly Domain.BankAccount _bankAccount;

    public When_editing_a_bank_account()
    {
        _sut = new EditBankAccountHandler(_bankAccountRepositoryMock.Object);
        _bankAccount = new Domain.BankAccount("Main account", "BE1234567890", "creator");
    }

    [Fact]
    public async Task It_should_throw_when_the_bank_account_is_not_found()
    {
        var command = new EditBankAccountCommand(Guid.NewGuid(), "New name", "BE1111111111", "admin");

        var action = () => _sut.Handle(command, CancellationToken.None);

        (await action.Should().ThrowAsync<ArgumentException>())
            .WithMessage($"No bankaccount found for Id {command.Id}*")
            .WithParameterName("Id");
    }

    [Fact]
    public async Task It_should_change_the_name_and_account_number()
    {
        _bankAccountRepositoryMock
            .Setup(x => x.GetByIdAsync(_bankAccount.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_bankAccount);
        var command = new EditBankAccountCommand(_bankAccount.Id, "Savings account", "BE0987654321", "admin");

        var result = await _sut.Handle(command, CancellationToken.None);

        result.Should().Be(_bankAccount.Id);
        _bankAccount.Name.Should().Be("Savings account");
        _bankAccount.AccountNumber.Should().Be("BE0987654321");
        _bankAccount.AuditEvents.Should().Contain(e => e.Description == "Changed name to Savings account");
        _bankAccount.AuditEvents.Should().Contain(e => e.Description == "Changed accountnumber to BE0987654321");
        _bankAccountRepositoryMock.Verify(x => x.SaveAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task It_should_not_add_audit_events_when_values_are_unchanged()
    {
        _bankAccountRepositoryMock
            .Setup(x => x.GetByIdAsync(_bankAccount.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_bankAccount);
        var command = new EditBankAccountCommand(_bankAccount.Id, "Main account", "BE1234567890", "admin");

        await _sut.Handle(command, CancellationToken.None);

        _bankAccount.AuditEvents.Should().ContainSingle(e => e.Description == "Created bankaccount");
        _bankAccountRepositoryMock.Verify(x => x.SaveAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
