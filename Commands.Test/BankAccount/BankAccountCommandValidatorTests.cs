using Commands.Handlers.BankAccount.AddBankAccount;
using Commands.Handlers.BankAccount.EditBankAccount;
using Commands.Handlers.Member.ExtendMembership;

using FluentAssertions;

using FluentValidation;

using Xunit;

namespace Commands.Test.BankAccount;

public class BankAccountCommandValidatorTests
{
    [Fact]
    public void It_should_accept_a_valid_add_bank_account_command()
    {
        var validator = new AddAccountCommandValidator();

        var result = validator.Validate(new AddBankAccountCommand("Main account", "BE1234567890", "admin"));

        result.IsValid.Should().BeTrue(string.Join("; ", result.Errors.Select(e => e.ErrorMessage)));
    }

    public static TheoryData<string, AddBankAccountCommand> InvalidAddCommands => new()
    {
        { "Empty name", new AddBankAccountCommand("", "BE1234567890", "admin") },
        { "Empty account number", new AddBankAccountCommand("Main account", "", "admin") },
        { "Too short account number", new AddBankAccountCommand("Main account", "BE12", "admin") },
        { "Too long account number", new AddBankAccountCommand("Main account", new string('B', 35), "admin") },
        { "No performing user", new AddBankAccountCommand("Main account", "BE1234567890", "") },
    };

    [Theory]
    [MemberData(nameof(InvalidAddCommands))]
    public void It_should_reject_an_invalid_add_bank_account_command(string name, AddBankAccountCommand command)
    {
        var validator = new AddAccountCommandValidator();

        var result = validator.Validate(command);

        result.IsValid.Should().BeFalse($"expected '{name}' to be rejected");
    }

    [Fact]
    public void It_should_accept_a_valid_edit_bank_account_command()
    {
        var validator = new EditBankAccountValidator();

        var result = validator.Validate(new EditBankAccountCommand(Guid.NewGuid(), "Main account", "BE1234567890", "admin"));

        result.IsValid.Should().BeTrue(string.Join("; ", result.Errors.Select(e => e.ErrorMessage)));
    }

    public static TheoryData<string, EditBankAccountCommand> InvalidEditCommands => new()
    {
        { "Empty id", new EditBankAccountCommand(Guid.Empty, "Main account", "BE1234567890", "admin") },
        { "Empty name", new EditBankAccountCommand(Guid.NewGuid(), "", "BE1234567890", "admin") },
        { "Too short account number", new EditBankAccountCommand(Guid.NewGuid(), "Main account", "BE12", "admin") },
        { "Too long account number", new EditBankAccountCommand(Guid.NewGuid(), "Main account", new string('B', 35), "admin") },
        { "No performing user", new EditBankAccountCommand(Guid.NewGuid(), "Main account", "BE1234567890", "") },
    };

    [Theory]
    [MemberData(nameof(InvalidEditCommands))]
    public void It_should_reject_an_invalid_edit_bank_account_command(string name, EditBankAccountCommand command)
    {
        var validator = new EditBankAccountValidator();

        var result = validator.Validate(command);

        result.IsValid.Should().BeFalse($"expected '{name}' to be rejected");
    }
}

public class ExtendMembershipCommandValidatorTests
{
    [Fact]
    public void It_should_accept_a_valid_command()
    {
        var validator = new ExtendMembershipCommandValidator();

        var result = validator.Validate(
            new ExtendMembershipCommand(Guid.NewGuid(), DateTime.Now.AddYears(1), "admin"));

        result.IsValid.Should().BeTrue(string.Join("; ", result.Errors.Select(e => e.ErrorMessage)));
    }

    [Fact]
    public void It_should_reject_an_empty_id()
    {
        var validator = new ExtendMembershipCommandValidator();

        var result = validator.Validate(
            new ExtendMembershipCommand(Guid.Empty, DateTime.Now.AddYears(1), "admin"));

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void It_should_reject_a_missing_performing_user()
    {
        var validator = new ExtendMembershipCommandValidator();

        var result = validator.Validate(
            new ExtendMembershipCommand(Guid.NewGuid(), DateTime.Now.AddYears(1), ""));

        result.IsValid.Should().BeFalse();
    }
}
