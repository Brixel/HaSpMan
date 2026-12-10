using FluentAssertions;

using Xunit;

namespace Domain.Test.BankAccount;

public class When_creating_a_bank_account
{
    [Fact]
    public void It_should_initialize_all_properties()
    {
        var bankAccount = new Domain.BankAccount("Main account", "BE1234567890", "admin");

        bankAccount.Id.Should().NotBeEmpty();
        bankAccount.Name.Should().Be("Main account");
        bankAccount.AccountNumber.Should().Be("BE1234567890");
    }

    [Fact]
    public void It_should_add_a_created_audit_event()
    {
        var bankAccount = new Domain.BankAccount("Main account", "BE1234567890", "admin");

        bankAccount.AuditEvents.Should().ContainSingle(e =>
            e.Description == "Created bankaccount"
            && e.PerformedBy == "admin");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void It_should_throw_when_the_name_is_empty(string name)
    {
        var action = () => new Domain.BankAccount(name, "BE1234567890", "admin");

        action.Should().Throw<ArgumentException>()
            .WithParameterName("name");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void It_should_throw_when_the_account_number_is_empty(string accountNumber)
    {
        var action = () => new Domain.BankAccount("Main account", accountNumber, "admin");

        action.Should().Throw<ArgumentException>()
            .WithParameterName("accountNumber");
    }
}

public class When_changing_a_bank_account
{
    private readonly Domain.BankAccount _bankAccount = new("Main account", "BE1234567890", "creator");

    [Fact]
    public void It_should_change_the_name_and_add_an_audit_event()
    {
        _bankAccount.ChangeName("Savings account", "admin");

        _bankAccount.Name.Should().Be("Savings account");
        _bankAccount.AuditEvents.Should().Contain(e =>
            e.Description == "Changed name to Savings account"
            && e.PerformedBy == "admin");
    }

    [Fact]
    public void It_should_not_add_an_audit_event_when_the_name_is_unchanged()
    {
        var eventCountBefore = _bankAccount.AuditEvents.Count;

        _bankAccount.ChangeName("Main account", "admin");

        _bankAccount.AuditEvents.Should().HaveCount(eventCountBefore);
    }

    [Fact]
    public void It_should_change_the_account_number_and_add_an_audit_event()
    {
        _bankAccount.ChangeAccountNumber("BE0987654321", "admin");

        _bankAccount.AccountNumber.Should().Be("BE0987654321");
        _bankAccount.AuditEvents.Should().Contain(e =>
            e.Description == "Changed accountnumber to BE0987654321"
            && e.PerformedBy == "admin");
    }

    [Fact]
    public void It_should_not_add_an_audit_event_when_the_account_number_is_unchanged()
    {
        var eventCountBefore = _bankAccount.AuditEvents.Count;

        _bankAccount.ChangeAccountNumber("BE1234567890", "admin");

        _bankAccount.AuditEvents.Should().HaveCount(eventCountBefore);
    }
}
