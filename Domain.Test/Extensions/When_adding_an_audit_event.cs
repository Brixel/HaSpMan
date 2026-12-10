using Domain.Extensions;

using FluentAssertions;

using Types;

using Xunit;

namespace Domain.Test.Extensions;

public class When_adding_an_audit_event
{
    [Fact]
    public void It_should_add_the_event_to_the_collection()
    {
        var events = new List<AuditEvent>();

        var result = events.AddEvent("Something happened", "admin");

        var auditEvent = events.Should().ContainSingle().Subject;
        auditEvent.Description.Should().Be("Something happened");
        auditEvent.PerformedBy.Should().Be("admin");
        auditEvent.Timestamp.Should().BeWithin(TimeSpan.FromMinutes(1)).Before(DateTimeOffset.UtcNow);
        result.Should().BeSameAs(events);
    }

    [Fact]
    public void It_should_add_the_event_on_top_of_existing_events()
    {
        var events = new List<AuditEvent> { new(DateTimeOffset.Now, "creator", "Created member") };

        events.AddEvent("Something happened", "admin");

        events.Should().HaveCount(2);
        events.Last().Description.Should().Be("Something happened");
    }
}
