using Domain.Test.FakerGenerators;

using FluentAssertions;

using Types;

using Xunit;

namespace Domain.Test.Member;

public class When_creating_a_member
{
    private static Address ValidAddress() => new("Main Street", "Antwerp", "Belgium", "2000", "1A");

    [Fact]
    public void It_should_initialize_all_properties()
    {
        var address = ValidAddress();
        var expiryDate = DateTimeOffset.Now.AddYears(1);

        var member = new Domain.Member(
            firstName: "Jane",
            lastName: "Doe",
            address: address,
            membershipFee: 20,
            performedBy: "admin",
            membershipExpiryDate: expiryDate,
            email: "jane@example.com",
            phoneNumber: "+3212345678");

        member.Id.Should().NotBeEmpty();
        member.FirstName.Should().Be("Jane");
        member.LastName.Should().Be("Doe");
        member.Name.Should().Be("Jane Doe");
        member.Address.Should().Be(address);
        member.Email.Should().Be("jane@example.com");
        member.PhoneNumber.Should().Be("+3212345678");
        member.MembershipFee.Should().Be(20);
        member.MembershipExpiryDate.Should().NotBeNull();
    }

    [Fact]
    public void It_should_add_a_created_audit_event()
    {
        var member = new Domain.Member(
            "Jane", "Doe", ValidAddress(), 20, "admin",
            email: "jane@example.com", phoneNumber: "+3212345678");

        member.AuditEvents.Should().ContainSingle(e =>
            e.Description == "Created member"
            && e.PerformedBy == "admin");
    }

    [Fact]
    public void It_should_have_no_membership_expiry_date_when_not_provided()
    {
        var member = new Domain.Member(
            "Jane", "Doe", ValidAddress(), 20, "admin",
            email: "jane@example.com");

        member.MembershipExpiryDate.Should().BeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void It_should_throw_when_the_first_name_is_empty(string firstName)
    {
        var action = () => new Domain.Member(
            firstName, "Doe", ValidAddress(), 20, "admin",
            email: "jane@example.com");

        action.Should().Throw<ArgumentException>()
            .WithParameterName("firstName");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void It_should_throw_when_the_last_name_is_empty(string lastName)
    {
        var action = () => new Domain.Member(
            "Jane", lastName, ValidAddress(), 20, "admin",
            email: "jane@example.com");

        action.Should().Throw<ArgumentException>()
            .WithParameterName("lastName");
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", "")]
    [InlineData(" ", " ")]
    public void It_should_throw_when_neither_email_nor_phone_number_is_provided(
        string? email, string? phoneNumber)
    {
        var action = () => new Domain.Member(
            "Jane", "Doe", ValidAddress(), 20, "admin",
            email: email!, phoneNumber: phoneNumber!);

        action.Should().Throw<ArgumentException>()
            .WithMessage("*Either email or phone number needs to be provided*");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void It_should_throw_when_the_street_is_empty(string street)
    {
        var address = ValidAddress() with { Street = street };

        var action = () => new Domain.Member(
            "Jane", "Doe", address, 20, "admin", email: "jane@example.com");

        action.Should().Throw<ArgumentException>()
            .WithParameterName("Street");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void It_should_throw_when_the_city_is_empty(string city)
    {
        var address = ValidAddress() with { City = city };

        var action = () => new Domain.Member(
            "Jane", "Doe", address, 20, "admin", email: "jane@example.com");

        action.Should().Throw<ArgumentException>()
            .WithParameterName("City");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void It_should_throw_when_the_country_is_empty(string country)
    {
        var address = ValidAddress() with { Country = country };

        var action = () => new Domain.Member(
            "Jane", "Doe", address, 20, "admin", email: "jane@example.com");

        action.Should().Throw<ArgumentException>()
            .WithParameterName("Country");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void It_should_throw_when_the_zip_code_is_empty(string zipCode)
    {
        var address = ValidAddress() with { ZipCode = zipCode };

        var action = () => new Domain.Member(
            "Jane", "Doe", address, 20, "admin", email: "jane@example.com");

        action.Should().Throw<ArgumentException>()
            .WithParameterName("ZipCode");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void It_should_throw_when_the_house_number_is_empty(string houseNumber)
    {
        var address = ValidAddress() with { HouseNumber = houseNumber };

        var action = () => new Domain.Member(
            "Jane", "Doe", address, 20, "admin", email: "jane@example.com");

        action.Should().Throw<ArgumentException>()
            .WithParameterName("HouseNumber");
    }

    [Fact]
    public void It_should_throw_when_the_membership_fee_is_negative()
    {
        var action = () => new Domain.Member(
            "Jane", "Doe", ValidAddress(), -1, "admin", email: "jane@example.com");

        action.Should().Throw<ArgumentException>()
            .WithParameterName("membershipFee");
    }

    [Fact]
    public void It_should_allow_a_zero_membership_fee()
    {
        var member = new Domain.Member(
            "Jane", "Doe", ValidAddress(), 0, "admin", email: "jane@example.com");

        member.MembershipFee.Should().Be(0);
    }

    [Fact]
    public void Generated_members_should_be_valid()
    {
        var member = FakerGenerator.Member.Generate();

        member.FirstName.Should().NotBeNullOrWhiteSpace();
        member.LastName.Should().NotBeNullOrWhiteSpace();
        member.Email.Should().NotBeNullOrWhiteSpace();
        member.MembershipFee.Should().BeGreaterThanOrEqualTo(0);
    }
}
