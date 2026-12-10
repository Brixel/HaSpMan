using FluentAssertions;

using Types;

using Xunit;

namespace Domain.Test.Member;

public class When_changing_the_membership_expiry_date
{
    private readonly Domain.Member _member;

    public When_changing_the_membership_expiry_date()
    {
        _member = new Domain.Member(
            "Jane", "Doe",
            new Address("Main Street", "Antwerp", "Belgium", "2000", "1A"),
            20, "creator",
            email: "jane@example.com");
    }

    [Fact]
    public void It_should_be_null_by_default()
    {
        _member.MembershipExpiryDate.Should().BeNull();
    }

    [Fact]
    public void It_should_set_the_expiry_date_to_the_end_of_the_month()
    {
        var requestedDate = new DateTimeOffset(new DateTime(2024, 3, 10, 13, 45, 12));

        _member.ChangeMembershipExpiryDate(requestedDate, "admin");

        // Compare the clock time rather than the instant: EndOfMonth keeps the
        // offset of the start of the month, which can be stale across DST transitions.
        _member.MembershipExpiryDate!.Value.DateTime
            .Should().Be(new DateTime(2024, 3, 31, 23, 59, 59));
        _member.AuditEvents.Should().Contain(e =>
            e.Description == $"Changed membership expiry date to {_member.MembershipExpiryDate}");
    }

    [Fact]
    public void It_should_be_able_to_clear_the_expiry_date()
    {
        _member.ChangeMembershipExpiryDate(DateTimeOffset.Now, "admin");
        var eventCountBefore = _member.AuditEvents.Count;

        _member.ChangeMembershipExpiryDate(null, "admin");

        _member.MembershipExpiryDate.Should().BeNull();
        _member.AuditEvents.Should().HaveCount(eventCountBefore + 1);
    }

    [Fact]
    public void It_should_not_add_an_audit_event_when_the_expiry_date_is_unchanged()
    {
        _member.ChangeMembershipExpiryDate(new DateTimeOffset(new DateTime(2024, 3, 10)), "admin");
        var eventCountBefore = _member.AuditEvents.Count;
        var storedExpiryDate = _member.MembershipExpiryDate;

        // Passing the exact stored (normalized) value is a no-op.
        // Note: passing another date in the same month is not, because the
        // equality check runs before the end-of-month normalization.
        _member.ChangeMembershipExpiryDate(storedExpiryDate, "admin");

        _member.MembershipExpiryDate.Should().Be(storedExpiryDate);
        _member.AuditEvents.Should().HaveCount(eventCountBefore);
    }

    [Fact]
    public void It_should_add_an_audit_event_when_another_date_in_the_same_month_is_requested()
    {
        _member.ChangeMembershipExpiryDate(new DateTimeOffset(new DateTime(2024, 3, 10)), "admin");
        var eventCountBefore = _member.AuditEvents.Count;

        // Both dates normalize to the same end-of-month value, but the equality
        // check runs before normalization, so this still counts as a change.
        _member.ChangeMembershipExpiryDate(new DateTimeOffset(new DateTime(2024, 3, 25)), "admin");

        _member.MembershipExpiryDate!.Value.DateTime
            .Should().Be(new DateTime(2024, 3, 31, 23, 59, 59));
        _member.AuditEvents.Should().HaveCount(eventCountBefore + 1);
    }
}

public class When_checking_whether_a_member_is_active
{
    private static Domain.Member CreateMember(DateTimeOffset? expiryDate) => new(
        "Jane", "Doe",
        new Address("Main Street", "Antwerp", "Belgium", "2000", "1A"),
        20, "creator",
        membershipExpiryDate: expiryDate,
        email: "jane@example.com");

    [Fact]
    public void A_member_without_expiry_date_should_be_active()
    {
        var member = CreateMember(null);

        member.IsActive().Should().BeTrue();
    }

    [Fact]
    public void A_member_with_an_expiry_date_in_the_future_should_be_active()
    {
        var member = CreateMember(DateTimeOffset.Now.AddMonths(1));

        member.IsActive().Should().BeTrue();
    }

    [Fact]
    public void A_member_with_an_expiry_date_in_the_past_should_not_be_active()
    {
        var member = CreateMember(DateTimeOffset.Now.AddMonths(-1));

        member.IsActive().Should().BeFalse();
    }

    [Fact]
    public void A_member_with_an_expiry_date_today_should_be_active()
    {
        var member = CreateMember(DateTimeOffset.Now.Date);

        member.IsActive().Should().BeTrue();
    }

    [Fact]
    public void The_is_active_expression_should_match_the_is_active_method()
    {
        var activeMember = CreateMember(null);
        var inactiveMember = CreateMember(DateTimeOffset.Now.AddMonths(-1));
        var compiledExpression = Domain.Member.IsActiveExpression.Compile();

        compiledExpression.Invoke(activeMember).Should().BeTrue();
        compiledExpression.Invoke(inactiveMember).Should().BeFalse();
    }
}
