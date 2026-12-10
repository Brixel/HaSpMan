using FluentAssertions;

using Types;

using Xunit;

namespace Types.Test;

public class AddressTests
{
    [Fact]
    public void ToString_should_render_the_full_address()
    {
        var address = new Address(
            Street: "Main Street",
            City: "Antwerp",
            Country: "Belgium",
            ZipCode: "2000",
            HouseNumber: "1A");

        address.ToString().Should().Be("Main Street 1A, 2000 Antwerp, Belgium");
    }

    [Fact]
    public void Addresses_with_the_same_values_should_be_equal()
    {
        var first = new Address("Main Street", "Antwerp", "Belgium", "2000", "1A");
        var second = new Address("Main Street", "Antwerp", "Belgium", "2000", "1A");

        first.Should().Be(second);
        first.GetHashCode().Should().Be(second.GetHashCode());
    }

    [Fact]
    public void Addresses_with_different_values_should_not_be_equal()
    {
        var first = new Address("Main Street", "Antwerp", "Belgium", "2000", "1A");
        var second = new Address("Other Street", "Antwerp", "Belgium", "2000", "1A");

        first.Should().NotBe(second);
    }
}

public class AuditEventTests
{
    [Fact]
    public void Audit_events_with_the_same_values_should_be_equal()
    {
        var timestamp = new DateTimeOffset(2023, 9, 1, 12, 0, 0, TimeSpan.Zero);
        var first = new AuditEvent(timestamp, "admin", "Created member");
        var second = new AuditEvent(timestamp, "admin", "Created member");

        first.Should().Be(second);
        first.GetHashCode().Should().Be(second.GetHashCode());
    }

    [Fact]
    public void Audit_events_with_different_descriptions_should_not_be_equal()
    {
        var timestamp = new DateTimeOffset(2023, 9, 1, 12, 0, 0, TimeSpan.Zero);
        var first = new AuditEvent(timestamp, "admin", "Created member");
        var second = new AuditEvent(timestamp, "admin", "Changed email");

        first.Should().NotBe(second);
    }
}
