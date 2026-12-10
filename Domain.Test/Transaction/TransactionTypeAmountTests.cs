using FluentAssertions;

using Types;

using Xunit;

namespace Domain.Test.Transaction;

public class TransactionTypeAmountTests
{
    [Fact]
    public void Equal_values_should_be_equal()
    {
        var first = new TransactionTypeAmount(TransactionType.DebitDonation, 10m);
        var second = new TransactionTypeAmount(TransactionType.DebitDonation, 10m);

        first.Equals(second).Should().BeTrue();
        first.GetHashCode().Should().Be(second.GetHashCode());
    }

    [Fact]
    public void The_same_instance_should_be_equal_to_itself()
    {
        var amount = new TransactionTypeAmount(TransactionType.DebitDonation, 10m);

        amount.Equals(amount).Should().BeTrue();
        amount.Should().Be(amount);
    }

    [Fact]
    public void Different_transaction_types_should_not_be_equal()
    {
        var first = new TransactionTypeAmount(TransactionType.DebitDonation, 10m);
        var second = new TransactionTypeAmount(TransactionType.DebitRefund, 10m);

        first.Equals(second).Should().BeFalse();
    }

    [Fact]
    public void Different_amounts_should_not_be_equal()
    {
        var first = new TransactionTypeAmount(TransactionType.DebitDonation, 10m);
        var second = new TransactionTypeAmount(TransactionType.DebitDonation, 20m);

        first.Equals(second).Should().BeFalse();
    }

    [Fact]
    public void Null_should_not_be_equal()
    {
        var amount = new TransactionTypeAmount(TransactionType.DebitDonation, 10m);

        amount.Equals(null).Should().BeFalse();
    }

    [Fact]
    public void A_different_type_of_object_should_not_be_equal()
    {
        var amount = new TransactionTypeAmount(TransactionType.DebitDonation, 10m);

        amount.Equals("not a transaction type amount").Should().BeFalse();
    }
}

public class TransactionAttachmentTests
{
    [Fact]
    public void It_should_combine_the_transaction_id_and_name_into_the_full_path()
    {
        var transactionId = Guid.NewGuid();

        var attachment = new TransactionAttachment(transactionId, "invoice.pdf");

        attachment.Name.Should().Be("invoice.pdf");
        attachment.FullPath.Should().Be(Path.Combine(transactionId.ToString(), "invoice.pdf"));
    }

    [Fact]
    public void It_should_throw_when_the_name_is_null()
    {
        // Path.Combine throws before the guard clause in the constructor is reached
        var action = () => new TransactionAttachment(Guid.NewGuid(), null!);

        action.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void It_should_throw_when_the_name_is_empty(string name)
    {
        var action = () => new TransactionAttachment(Guid.NewGuid(), name);

        action.Should().Throw<ArgumentException>()
            .WithParameterName("name");
    }
}
