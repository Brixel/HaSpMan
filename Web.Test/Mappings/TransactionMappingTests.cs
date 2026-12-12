using AutoMapper;

using Commands.Handlers.Transaction.AddCreditTransaction;
using Commands.Handlers.Transaction.AddDebitTransaction;

using FluentAssertions;

using Queries.Members.Handlers.AutocompleteMember;
using Queries.Transactions.ViewModels;

using Types;

using Web.Models;

using Xunit;

using TransactionType = Types.TransactionType;

namespace Web.Test.Mappings;

public class TransactionMappingTests
{
    private readonly IMapper _mapper = TestMapper.Create();

    private static TransactionForm ValidForm() => new()
    {
        Counterparty = new AutocompleteCounterparty("ACME Corp", Guid.NewGuid()),
        BankAccountId = Guid.NewGuid(),
        ReceivedDateTime = new DateTime(2024, 10, 1),
        Description = "A description",
        FinancialYearId = Guid.NewGuid(),
        TransactionTypeAmounts = new List<TransactionTypeAmountForm>
        {
            new(TransactionType.DebitDonation, 10m),
            new(TransactionType.DebitRefund, 5m)
        },
        NewTransactionAttachments = new List<NewTransactionAttachment>
        {
            new("invoice.pdf", "application/pdf", "/tmp/invoice.pdf")
        }
    };

    [Fact]
    public void It_should_map_a_transaction_form_to_an_add_debit_transaction_command()
    {
        var form = ValidForm();

        var command = _mapper.Map<AddDebitTransactionCommand>(form);

        command.CounterPartyName.Should().Be("ACME Corp");
        command.MemberId.Should().Be(form.Counterparty.MemberId);
        command.BankAccountId.Should().Be(form.BankAccountId!.Value);
        command.ReceivedDateTime.Should().Be(new DateTimeOffset(new DateTime(2024, 10, 1)));
        command.Description.Should().Be("A description");
        command.FinancialYearId.Should().Be(form.FinancialYearId!.Value);
        command.TransactionTypeAmounts.Should().BeEquivalentTo(new List<Domain.TransactionTypeAmount>
        {
            new(TransactionType.DebitDonation, 10m),
            new(TransactionType.DebitRefund, 5m)
        });
        command.NewAttachmentFiles.Should().ContainSingle(f =>
            f.FileName == "invoice.pdf"
            && f.ContentType == "application/pdf"
            && f.UnsafePath == "/tmp/invoice.pdf");
    }

    [Fact]
    public void It_should_map_a_transaction_form_to_an_add_credit_transaction_command()
    {
        var form = ValidForm();

        var command = _mapper.Map<AddCreditTransactionCommand>(form);

        command.CounterPartyName.Should().Be("ACME Corp");
        command.MemberId.Should().Be(form.Counterparty.MemberId);
        command.BankAccountId.Should().Be(form.BankAccountId!.Value);
        command.Description.Should().Be("A description");
        command.TransactionTypeAmounts.Should().HaveCount(2);
    }

    [Fact]
    public void It_should_map_a_transaction_detail_to_a_transaction_form()
    {
        var transactionDetail = new TransactionDetail(
            Guid.NewGuid(),
            "A description",
            "ACME Corp",
            Guid.NewGuid(),
            Guid.NewGuid(),
            15.5m,
            new DateTimeOffset(new DateTime(2024, 10, 1, 13, 45, 0)),
            new List<Queries.Transactions.ViewModels.TransactionTypeAmount>
            {
                new(TransactionType.DebitDonation, 10m)
            },
            new List<Queries.Transactions.ViewModels.TransactionAttachment>
            {
                new("invoice.pdf", "some-id/invoice.pdf")
            },
            Queries.Transactions.ViewModels.TransactionType.Debit,
            ReadOnly: false);

        var form = _mapper.Map<TransactionForm>(transactionDetail);

        form.Id.Should().Be(transactionDetail.Id);
        form.ReceivedDateTime.Should().Be(new DateTime(2024, 10, 1, 13, 45, 0));
        form.Counterparty.Name.Should().Be("ACME Corp");
        form.Counterparty.MemberId.Should().Be(transactionDetail.MemberId);
        form.BankAccountId.Should().Be(transactionDetail.BankAccountId);
        form.Description.Should().Be("A description");
        form.TransactionTypeAmounts.Should().ContainSingle(a =>
            a.TransactionType == TransactionType.DebitDonation && a.Amount == 10m);
        form.TransactionAttachments.Should().ContainSingle(a => a.FileName == "invoice.pdf");
        form.NewTransactionAttachments.Should().BeEmpty();
        form.NewMembershipExpirationDate.Should().BeNull();
        form.ExtendMembershipViaTransaction.Should().BeFalse();
    }
}
