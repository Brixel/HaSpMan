using FluentAssertions;

using Types;

using Xunit;

namespace Types.Test;

public class DateTimeOffsetExtensionMethodsTests
{
    [Theory]
    [InlineData(2023, 1, 15)]
    [InlineData(2023, 1, 1)]
    [InlineData(2023, 1, 31)]
    [InlineData(2023, 12, 15)]
    [InlineData(2024, 2, 29)]
    public void StartOfMonth_should_return_midnight_on_the_first_day_of_the_month(
        int year, int month, int day)
    {
        var input = new DateTimeOffset(new DateTime(year, month, day, 13, 45, 12));

        var result = input.StartOfMonth();

        result.Should().Be(new DateTimeOffset(new DateTime(year, month, 1)));
    }

    [Theory]
    [InlineData(2023, 1, 15, 1)]
    [InlineData(2023, 2, 10, 2)]
    [InlineData(2024, 2, 10, 2)]
    [InlineData(2023, 4, 30, 4)]
    [InlineData(2023, 12, 1, 12)]
    public void EndOfMonth_should_return_the_last_second_of_the_month(
        int year, int month, int day, int expectedEndMonth)
    {
        var input = new DateTimeOffset(new DateTime(year, month, day, 13, 45, 12));

        var result = input.EndOfMonth();

        var lastDay = DateTime.DaysInMonth(year, expectedEndMonth);
        result.Should().Be(new DateTimeOffset(new DateTime(year, expectedEndMonth, lastDay, 23, 59, 59)));
    }
}

public class EnumTypeExtensionsTests
{
    [Theory]
    [InlineData(TransactionType.DebitDonation, "Donation")]
    [InlineData(TransactionType.DebitMemberFee, "Membership fee")]
    [InlineData(TransactionType.DebitWorkshopFee, "Workshop fee")]
    [InlineData(TransactionType.CreditAcquisitionConsumables, "Acquisition of consumables")]
    [InlineData(TransactionType.CreditAcquisitionGoodsAndServices, "Acquisition of goods and services")]
    [InlineData(TransactionType.CreditBankCosts, "Bank costs")]
    [InlineData(TransactionType.CreditFixedCosts, "Fixed costs")]
    [InlineData(TransactionType.InternalBank, "Internal bank transfer")]
    [InlineData(TransactionType.DebitSaleConsumables, "Sale of consumables")]
    [InlineData(TransactionType.DebitSaleGoodsAndServices, "Sale of goods and services")]
    [InlineData(TransactionType.DebitRefund, "Refund")]
    public void GetDescription_should_return_the_description_attribute(
        TransactionType transactionType, string expected)
    {
        transactionType.GetDescription().Should().Be(expected);
    }

    [Fact]
    public void GetDescription_should_return_the_member_name_when_no_description_attribute_is_present()
    {
        var value = EnumWithoutDescription.First;

        value.GetDescription().Should().Be("First");
    }

    [Fact]
    public void GetDescription_should_return_the_value_name_for_undefined_enum_values()
    {
        var value = (TransactionType)999;

        value.GetDescription().Should().Be("999");
    }

    private enum EnumWithoutDescription
    {
        First
    }
}
