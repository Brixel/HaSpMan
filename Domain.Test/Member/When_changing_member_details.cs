using FluentAssertions;

using Types;

using Xunit;

namespace Domain.Test.Member;

public class When_changing_member_details
{
    private readonly Domain.Member _member;

    public When_changing_member_details()
    {
        _member = new Domain.Member(
            "Jane", "Doe",
            new Address("Main Street", "Antwerp", "Belgium", "2000", "1A"),
            20, "creator",
            email: "jane@example.com",
            phoneNumber: "+3212345678");
    }

    private int AuditEventCount => _member.AuditEvents.Count;

    [Fact]
    public void It_should_change_the_name_and_add_an_audit_event()
    {
        _member.ChangeName("Janet", "Smith", "admin");

        _member.FirstName.Should().Be("Janet");
        _member.LastName.Should().Be("Smith");
        _member.Name.Should().Be("Janet Smith");
        _member.AuditEvents.Should().Contain(e =>
            e.Description == "Changed name to Janet Smith"
            && e.PerformedBy == "admin");
    }

    [Fact]
    public void It_should_not_add_an_audit_event_when_the_name_is_unchanged()
    {
        var eventCountBefore = AuditEventCount;

        _member.ChangeName("Jane", "Doe", "admin");

        _member.Name.Should().Be("Jane Doe");
        _member.AuditEvents.Should().HaveCount(eventCountBefore);
    }

    [Fact]
    public void It_should_change_the_email_and_add_an_audit_event()
    {
        _member.ChangeEmail("janet@example.com", "admin");

        _member.Email.Should().Be("janet@example.com");
        _member.AuditEvents.Should().Contain(e => e.Description == "Changed email to janet@example.com");
    }

    [Fact]
    public void It_should_not_add_an_audit_event_when_the_email_is_unchanged()
    {
        var eventCountBefore = AuditEventCount;

        _member.ChangeEmail("jane@example.com", "admin");

        _member.Email.Should().Be("jane@example.com");
        _member.AuditEvents.Should().HaveCount(eventCountBefore);
    }

    [Fact]
    public void It_should_not_allow_clearing_the_email_when_no_phone_number_is_set()
    {
        var member = new Domain.Member(
            "Jane", "Doe",
            new Address("Main Street", "Antwerp", "Belgium", "2000", "1A"),
            20, "creator",
            email: "jane@example.com");

        var action = () => member.ChangeEmail("", "admin");

        action.Should().Throw<ArgumentException>()
            .WithParameterName("email");
        member.Email.Should().Be("jane@example.com");
    }

    [Fact]
    public void It_should_allow_clearing_the_email_when_a_phone_number_is_set()
    {
        _member.ChangeEmail("", "admin");

        _member.Email.Should().BeEmpty();
    }

    [Fact]
    public void It_should_change_the_phone_number_and_add_an_audit_event()
    {
        _member.ChangePhoneNumber("+3287654321", "admin");

        _member.PhoneNumber.Should().Be("+3287654321");
        _member.AuditEvents.Should().Contain(e => e.Description == "Changed phone number to +3287654321");
    }

    [Fact]
    public void It_should_not_add_an_audit_event_when_the_phone_number_is_unchanged()
    {
        var eventCountBefore = AuditEventCount;

        _member.ChangePhoneNumber("+3212345678", "admin");

        _member.PhoneNumber.Should().Be("+3212345678");
        _member.AuditEvents.Should().HaveCount(eventCountBefore);
    }

    [Fact]
    public void It_should_not_allow_clearing_the_phone_number_when_no_email_is_set()
    {
        var member = new Domain.Member(
            "Jane", "Doe",
            new Address("Main Street", "Antwerp", "Belgium", "2000", "1A"),
            20, "creator",
            phoneNumber: "+3212345678");

        var action = () => member.ChangePhoneNumber("", "admin");

        action.Should().Throw<ArgumentException>()
            .WithParameterName("phoneNumber");
        member.PhoneNumber.Should().Be("+3212345678");
    }

    [Fact]
    public void It_should_allow_clearing_the_phone_number_when_an_email_is_set()
    {
        _member.ChangePhoneNumber("", "admin");

        _member.PhoneNumber.Should().BeEmpty();
    }

    [Fact]
    public void It_should_change_the_address_and_add_an_audit_event()
    {
        var newAddress = new Address("Other Street", "Ghent", "Belgium", "9000", "2B");

        _member.ChangeAddress(newAddress, "admin");

        _member.Address.Should().Be(newAddress);
        _member.AuditEvents.Should().Contain(e =>
            e.Description == $"Changed address to {newAddress}");
    }

    [Fact]
    public void It_should_not_add_an_audit_event_when_the_address_is_unchanged()
    {
        var eventCountBefore = AuditEventCount;
        var sameAddress = new Address("Main Street", "Antwerp", "Belgium", "2000", "1A");

        _member.ChangeAddress(sameAddress, "admin");

        _member.Address.Should().Be(sameAddress);
        _member.AuditEvents.Should().HaveCount(eventCountBefore);
    }

    [Fact]
    public void It_should_change_the_membership_fee_and_add_an_audit_event()
    {
        _member.ChangeMembershipFee(30, "admin");

        _member.MembershipFee.Should().Be(30);
        _member.AuditEvents.Should().Contain(e => e.Description == "Changed membership fee to 30");
    }

    [Fact]
    public void It_should_not_add_an_audit_event_when_the_membership_fee_is_unchanged()
    {
        var eventCountBefore = AuditEventCount;

        _member.ChangeMembershipFee(20, "admin");

        _member.MembershipFee.Should().Be(20);
        _member.AuditEvents.Should().HaveCount(eventCountBefore);
    }
}
