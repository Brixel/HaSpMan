using Commands.Handlers.Member.AddMember;
using Commands.Handlers.Member.EditMember;

using FluentAssertions;

using FluentValidation;

using Types;

using Xunit;

namespace Commands.Test.Member;

public class MemberCommandValidatorTests
{
    private static Address ValidAddress() =>
        new("Main Street", "Antwerp", "Belgium", "2000", "1A");

    private static AddMemberCommand ValidAddCommand() => new(
        FirstName: "Jane",
        LastName: "Doe",
        Address: ValidAddress(),
        Email: "jane@example.com",
        PhoneNumber: "+3212345678",
        MembershipFee: 20,
        MembershipExpiryDate: DateTimeOffset.Now.AddYears(1),
        PerformingUser: "admin");

    private static EditMemberCommand ValidEditCommand() => new(
        Id: Guid.NewGuid(),
        FirstName: "Jane",
        LastName: "Doe",
        Address: ValidAddress(),
        Email: "jane@example.com",
        PhoneNumber: "+3212345678",
        MembershipFee: 20,
        MembershipExpiryDate: null,
        PerformingUser: "admin");

    public static TheoryData<string, AddMemberCommand> InvalidAddCommands => new()
    {
        { "Empty first name", ValidAddCommand() with { FirstName = "" } },
        { "Too long first name", ValidAddCommand() with { FirstName = new string('a', 51) } },
        { "Empty last name", ValidAddCommand() with { LastName = "" } },
        { "Too long last name", ValidAddCommand() with { LastName = new string('a', 51) } },
        { "Neither email nor phone number", ValidAddCommand() with { Email = "", PhoneNumber = "" } },
        { "Invalid email address", ValidAddCommand() with { Email = "not-an-email" } },
        { "Too long email address", ValidAddCommand() with { Email = $"{new string('a', 90)}@example.com" } },
        { "Too long phone number", ValidAddCommand() with { PhoneNumber = new string('0', 51) } },
        { "Negative membership fee", ValidAddCommand() with { MembershipFee = -1 } },
        { "No performing user", ValidAddCommand() with { PerformingUser = "" } },
        { "Empty street", ValidAddCommand() with { Address = ValidAddress() with { Street = "" } } },
        { "Too long street", ValidAddCommand() with { Address = ValidAddress() with { Street = new string('a', 201) } } },
        { "Empty city", ValidAddCommand() with { Address = ValidAddress() with { City = "" } } },
        { "Empty country", ValidAddCommand() with { Address = ValidAddress() with { Country = "" } } },
        { "Empty zip code", ValidAddCommand() with { Address = ValidAddress() with { ZipCode = "" } } },
        { "Too long zip code", ValidAddCommand() with { Address = ValidAddress() with { ZipCode = new string('0', 11) } } },
        { "Empty house number", ValidAddCommand() with { Address = ValidAddress() with { HouseNumber = "" } } },
        { "Too long house number", ValidAddCommand() with { Address = ValidAddress() with { HouseNumber = new string('0', 16) } } },
    };

    [Fact]
    public void It_should_accept_a_valid_add_member_command()
    {
        var validator = new AddMemberCommandValidator();

        var result = validator.Validate(ValidAddCommand());

        result.IsValid.Should().BeTrue(string.Join("; ", result.Errors.Select(e => $"{e.PropertyName}: {e.ErrorMessage}")));
    }

    [Theory]
    [MemberData(nameof(InvalidAddCommands))]
    public void It_should_reject_an_invalid_add_member_command(string name, AddMemberCommand command)
    {
        var validator = new AddMemberCommandValidator();

        var result = validator.Validate(command);

        result.IsValid.Should().BeFalse($"expected '{name}' to be rejected");
    }

    [Fact]
    public void It_should_accept_a_zero_membership_fee()
    {
        var validator = new AddMemberCommandValidator();

        var result = validator.Validate(ValidAddCommand() with { MembershipFee = 0 });

        result.IsValid.Should().BeTrue(string.Join("; ", result.Errors.Select(e => $"{e.PropertyName}: {e.ErrorMessage}")));
    }

    public static TheoryData<string, EditMemberCommand> InvalidEditCommands => new()
    {
        { "Empty first name", ValidEditCommand() with { FirstName = "" } },
        { "Empty last name", ValidEditCommand() with { LastName = "" } },
        { "Neither email nor phone number", ValidEditCommand() with { Email = "", PhoneNumber = "" } },
        { "Invalid email address", ValidEditCommand() with { Email = "not-an-email" } },
        { "Negative membership fee", ValidEditCommand() with { MembershipFee = -1 } },
        { "No performing user", ValidEditCommand() with { PerformingUser = "" } },
        { "Empty street", ValidEditCommand() with { Address = ValidAddress() with { Street = "" } } },
        { "Empty city", ValidEditCommand() with { Address = ValidAddress() with { City = "" } } },
        { "Empty country", ValidEditCommand() with { Address = ValidAddress() with { Country = "" } } },
        { "Empty zip code", ValidEditCommand() with { Address = ValidAddress() with { ZipCode = "" } } },
        { "Empty house number", ValidEditCommand() with { Address = ValidAddress() with { HouseNumber = "" } } },
    };

    [Fact]
    public void It_should_accept_a_valid_edit_member_command()
    {
        var validator = new EditMemberCommandValidator();

        var result = validator.Validate(ValidEditCommand());

        result.IsValid.Should().BeTrue(string.Join("; ", result.Errors.Select(e => $"{e.PropertyName}: {e.ErrorMessage}")));
    }

    [Theory]
    [MemberData(nameof(InvalidEditCommands))]
    public void It_should_reject_an_invalid_edit_member_command(string name, EditMemberCommand command)
    {
        var validator = new EditMemberCommandValidator();

        var result = validator.Validate(command);

        result.IsValid.Should().BeFalse($"expected '{name}' to be rejected");
    }
}
