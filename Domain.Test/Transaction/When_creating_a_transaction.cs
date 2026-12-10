using FluentAssertions;

using Types;

using Xunit;

namespace Domain.Test.Transaction;

public class When_creating_a_transaction
{
    private static readonly Guid BankAccountId = Guid.NewGuid();

    private static CreditTransaction CreateTransaction(
        decimal amount = 20m,
        DateTimeOffset? receivedDateTime = null,
        ICollection<TransactionAttachment>? attachments = null,
        ICollection<TransactionTypeAmount>? transactionTypeAmounts = null) =>
        new(
            counterPartyName: "ACME Corp",
            bankAccountId: BankAccountId,
            amount: amount,
            receivedDateTime: receivedDateTime ?? DateTimeOffset.Now.AddDays(-1),
            description: "A description",
            attachments: attachments ?? new List<TransactionAttachment>(),
            memberId: null,
            transactionTypeAmounts: transactionTypeAmounts ?? new List<TransactionTypeAmount>());

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void It_should_initialize_all_properties(bool isCreditTransaction)
    {
        var memberId = Guid.NewGuid();
        var receivedDateTime = DateTimeOffset.Now.AddDays(-2);
        var attachments = new List<TransactionAttachment>();
        var typeAmounts = new List<TransactionTypeAmount> { new(TransactionType.DebitDonation, 20m) };

        Domain.Transaction transaction = isCreditTransaction
            ? new CreditTransaction("ACME Corp", BankAccountId, 20m, receivedDateTime, "A description",
                attachments, memberId, typeAmounts)
            : new DebitTransaction("ACME Corp", BankAccountId, 20m, receivedDateTime, "A description",
                attachments, memberId, typeAmounts);

        transaction.Id.Should().NotBeEmpty();
        transaction.CounterPartyName.Should().Be("ACME Corp");
        transaction.BankAccountId.Should().Be(BankAccountId);
        transaction.MemberId.Should().Be(memberId);
        transaction.Amount.Should().Be(20m);
        transaction.ReceivedDateTime.Should().Be(receivedDateTime);
        transaction.Description.Should().Be("A description");
        transaction.Attachments.Should().BeSameAs(attachments);
        transaction.TransactionTypeAmounts.Should().BeSameAs(typeAmounts);
        transaction.ReadOnly.Should().BeFalse();
        transaction.DateFiled.Should().BeWithin(TimeSpan.FromMinutes(1)).Before(DateTimeOffset.Now);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void It_should_throw_when_the_counter_party_name_is_empty(string? counterPartyName)
    {
        var action = () => new CreditTransaction(
            counterPartyName!, BankAccountId, 20m, DateTimeOffset.Now.AddDays(-1),
            "A description", new List<TransactionAttachment>(), null, new List<TransactionTypeAmount>());

        action.Should().Throw<ArgumentNullException>()
            .WithParameterName("counterPartyName");
    }

    [Fact]
    public void It_should_throw_when_the_amount_is_negative()
    {
        var action = () => CreateTransaction(amount: -1m);

        action.Should().Throw<ArgumentException>()
            .WithParameterName("amount");
    }

    [Fact]
    public void It_should_throw_when_the_received_date_is_in_the_future()
    {
        var action = () => CreateTransaction(receivedDateTime: DateTimeOffset.Now.AddDays(1));

        action.Should().Throw<ArgumentException>()
            .WithMessage("*Received date can not be set in the future*")
            .WithParameterName("receivedDateTime");
    }

    [Fact]
    public void It_should_allow_a_received_date_of_now()
    {
        var action = () => CreateTransaction(receivedDateTime: DateTimeOffset.Now);

        action.Should().NotThrow();
    }

    [Fact]
    public void It_should_throw_when_the_attachments_collection_is_null()
    {
        var action = () => new CreditTransaction(
            "ACME Corp", BankAccountId, 20m, DateTimeOffset.Now.AddDays(-1),
            "A description", null!, null, new List<TransactionTypeAmount>());

        action.Should().Throw<ArgumentNullException>()
            .WithParameterName("attachments");
    }

    [Fact]
    public void It_should_throw_when_the_transaction_type_amounts_collection_is_null()
    {
        var action = () => new CreditTransaction(
            "ACME Corp", BankAccountId, 20m, DateTimeOffset.Now.AddDays(-1),
            "A description", new List<TransactionAttachment>(), null, null!);

        action.Should().Throw<ArgumentNullException>()
            .WithParameterName("transactionTypeAmounts");
    }
}
