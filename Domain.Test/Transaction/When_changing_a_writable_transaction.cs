using FluentAssertions;

using Types;

using Xunit;

namespace Domain.Test.Transaction;

public class When_changing_a_writable_transaction
{
    private readonly CreditTransaction _transaction;

    public When_changing_a_writable_transaction()
    {
        _transaction = new CreditTransaction(
            "ACME Corp", Guid.NewGuid(), 10m, DateTimeOffset.Now.AddDays(-2),
            "A description",
            new List<TransactionAttachment>(),
            null,
            new List<TransactionTypeAmount> { new(TransactionType.DebitDonation, 10m) });
    }

    [Fact]
    public void It_should_change_the_counter_party()
    {
        var memberId = Guid.NewGuid();

        _transaction.ChangeCounterParty("New counter party", memberId);

        _transaction.CounterPartyName.Should().Be("New counter party");
        _transaction.MemberId.Should().Be(memberId);
    }

    [Fact]
    public void It_should_not_change_the_counter_party_when_values_are_equal()
    {
        var memberId = Guid.NewGuid();
        _transaction.ChangeCounterParty("New counter party", memberId);

        _transaction.ChangeCounterParty("New counter party", memberId);

        _transaction.CounterPartyName.Should().Be("New counter party");
        _transaction.MemberId.Should().Be(memberId);
    }

    [Fact]
    public void It_should_change_the_bank_account_id()
    {
        var newBankAccountId = Guid.NewGuid();

        _transaction.ChangeBankAccountId(newBankAccountId);

        _transaction.BankAccountId.Should().Be(newBankAccountId);
    }

    [Fact]
    public void It_should_change_the_received_date_time_when_it_is_not_in_the_future()
    {
        var newReceivedDateTime = DateTimeOffset.Now.AddDays(-3);

        _transaction.ChangeReceivedDateTime(newReceivedDateTime);

        _transaction.ReceivedDateTime.Should().Be(newReceivedDateTime);
    }

    [Fact]
    public void It_should_throw_when_the_new_received_date_time_is_in_the_future()
    {
        var action = () => _transaction.ChangeReceivedDateTime(DateTimeOffset.Now.AddDays(1));

        action.Should().Throw<ArgumentException>()
            .WithMessage("*Received date is set to be in the future*")
            .WithParameterName("receivedDateTime");
    }

    [Fact]
    public void It_should_change_the_amount_when_it_matches_the_type_amounts()
    {
        var newTypeAmounts = new List<TransactionTypeAmount>
        {
            new(TransactionType.DebitDonation, 7m),
            new(TransactionType.DebitRefund, 8m)
        };

        _transaction.ChangeAmount(15m, newTypeAmounts);

        _transaction.Amount.Should().Be(15m);
        _transaction.TransactionTypeAmounts.Should().BeEquivalentTo(newTypeAmounts);
    }

    [Fact]
    public void It_should_throw_when_the_amount_does_not_match_the_sum_of_type_amounts()
    {
        var newTypeAmounts = new List<TransactionTypeAmount>
        {
            new(TransactionType.DebitDonation, 7m),
            new(TransactionType.DebitRefund, 8m)
        };

        var action = () => _transaction.ChangeAmount(20m, newTypeAmounts);

        action.Should().Throw<ArgumentException>()
            .WithMessage("*Sum of the transaction type amounts (15) does not match total amount: 20*")
            .WithParameterName("amount");
    }

    [Fact]
    public void It_should_not_change_the_amount_when_values_are_equal()
    {
        var equalTypeAmounts = new List<TransactionTypeAmount>
        {
            new(TransactionType.DebitDonation, 10m)
        };

        _transaction.ChangeAmount(10m, equalTypeAmounts);

        _transaction.Amount.Should().Be(10m);
        _transaction.TransactionTypeAmounts.Should().HaveCount(1);
    }

    [Fact]
    public void It_should_change_the_description()
    {
        _transaction.ChangeDescription("A new description");

        _transaction.Description.Should().Be("A new description");
    }

    [Fact]
    public void It_should_not_change_the_description_when_it_is_equal()
    {
        _transaction.ChangeDescription("A description");

        _transaction.Description.Should().Be("A description");
    }

    [Fact]
    public void It_should_become_read_only_when_marked_as_such()
    {
        _transaction.SetAsReadOnly();

        _transaction.ReadOnly.Should().BeTrue();
    }
}

public class When_adding_attachments_to_a_transaction
{
    [Fact]
    public void It_should_add_the_attachments_to_the_collection()
    {
        var transaction = new CreditTransaction(
            "ACME Corp", Guid.NewGuid(), 10m, DateTimeOffset.Now.AddDays(-1),
            "A description",
            new List<TransactionAttachment>(),
            null,
            new List<TransactionTypeAmount> { new(TransactionType.DebitDonation, 10m) });

        var attachments = new List<TransactionAttachment>
        {
            new(transaction.Id, "invoice.pdf"),
            new(transaction.Id, "receipt.pdf")
        };

        transaction.AddAttachments(attachments);

        transaction.Attachments.Should().HaveCount(2)
            .And.Contain(a => a.Name == "invoice.pdf")
            .And.Contain(a => a.Name == "receipt.pdf");
    }

    [Fact]
    public void It_should_add_attachments_on_top_of_existing_ones()
    {
        var transaction = new CreditTransaction(
            "ACME Corp", Guid.NewGuid(), 10m, DateTimeOffset.Now.AddDays(-1),
            "A description",
            new List<TransactionAttachment> { new(Guid.NewGuid(), "existing.pdf") },
            null,
            new List<TransactionTypeAmount> { new(TransactionType.DebitDonation, 10m) });

        transaction.AddAttachments(new List<TransactionAttachment> { new(transaction.Id, "extra.pdf") });

        transaction.Attachments.Should().HaveCount(2)
            .And.Contain(a => a.Name == "existing.pdf")
            .And.Contain(a => a.Name == "extra.pdf");
    }
}
