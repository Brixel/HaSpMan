using Commands.Handlers.Transaction.AddAttachments;
using Commands.Handlers.Transaction.AddCreditTransaction;
using Commands.Handlers.Transaction.AddDebitTransaction;
using Commands.Handlers.Transaction.EditTransaction;

using FluentAssertions;

using FluentValidation;

using Types;

using Xunit;

using AttachmentFile = Commands.Handlers.AttachmentFile;

namespace Commands.Test.Transaction;

public class TransactionCommandValidatorTests
{
    private static readonly ICollection<Domain.TransactionTypeAmount> ValidTypeAmounts =
        new List<Domain.TransactionTypeAmount> { new(TransactionType.DebitDonation, 10m) };
    private static readonly ICollection<AttachmentFile> ValidAttachments =
        new List<AttachmentFile> { new("invoice.pdf", "application/pdf", "/tmp/invoice.pdf") };

    private static AddCreditTransactionCommand ValidCreditCommand() => new(
        CounterPartyName: "ACME Corp",
        BankAccountId: Guid.NewGuid(),
        ReceivedDateTime: DateTimeOffset.Now.AddDays(-1),
        Description: "A description",
        MemberId: null,
        TransactionTypeAmounts: ValidTypeAmounts,
        NewAttachmentFiles: ValidAttachments,
        FinancialYearId: Guid.NewGuid());

    private static AddDebitTransactionCommand ValidDebitCommand() => new(
        CounterPartyName: "ACME Corp",
        BankAccountId: Guid.NewGuid(),
        ReceivedDateTime: DateTimeOffset.Now.AddDays(-1),
        Description: "A description",
        MemberId: null,
        TransactionTypeAmounts: ValidTypeAmounts,
        NewAttachmentFiles: ValidAttachments,
        FinancialYearId: Guid.NewGuid());

    private static EditTransactionCommand ValidEditCommand() => new(
        Id: Guid.NewGuid(),
        CounterPartyName: "ACME Corp",
        MemberId: null,
        BankAccountId: Guid.NewGuid(),
        ReceivedDateTime: DateTimeOffset.Now.AddDays(-1),
        Description: "A description",
        TransactionTypeAmounts: ValidTypeAmounts,
        NewAttachmentFiles: ValidAttachments,
        FinancialYearId: Guid.NewGuid());

    [Fact]
    public void It_should_accept_a_valid_add_credit_transaction_command()
    {
        var validator = new AddCreditTransactionCommandValidator();

        var result = validator.Validate(ValidCreditCommand());

        result.IsValid.Should().BeTrue(string.Join("; ", result.Errors.Select(e => e.ErrorMessage)));
    }

    [Fact]
    public void It_should_accept_a_valid_add_debit_transaction_command()
    {
        var validator = new AddDebitTransactionCommandValidator();

        var result = validator.Validate(ValidDebitCommand());

        result.IsValid.Should().BeTrue(string.Join("; ", result.Errors.Select(e => e.ErrorMessage)));
    }

    [Fact]
    public void It_should_accept_a_valid_edit_transaction_command()
    {
        var validator = new EditTransactionCommandValidator();

        var result = validator.Validate(ValidEditCommand());

        result.IsValid.Should().BeTrue(string.Join("; ", result.Errors.Select(e => e.ErrorMessage)));
    }

    public static TheoryData<string, AddCreditTransactionCommand> InvalidCreditCommands => new()
    {
        { "Empty counter party name", ValidCreditCommand() with { CounterPartyName = "" } },
        { "Too long counter party name", ValidCreditCommand() with { CounterPartyName = new string('a', 121) } },
        { "Empty description", ValidCreditCommand() with { Description = "" } },
        { "Too long description", ValidCreditCommand() with { Description = new string('a', 1001) } },
        { "Empty bank account id", ValidCreditCommand() with { BankAccountId = Guid.Empty } },
        { "Empty received date time", ValidCreditCommand() with { ReceivedDateTime = default } },
        { "Future received date time", ValidCreditCommand() with { ReceivedDateTime = DateTimeOffset.Now.AddDays(1) } },
        { "Empty financial year id", ValidCreditCommand() with { FinancialYearId = Guid.Empty } },
        {
            "Type amount with a non-positive amount",
            ValidCreditCommand() with
            {
                TransactionTypeAmounts = new List<Domain.TransactionTypeAmount> { new(TransactionType.DebitDonation, 0m) }
            }
        },
        {
            "Type amount with an undefined transaction type",
            ValidCreditCommand() with
            {
                TransactionTypeAmounts = new List<Domain.TransactionTypeAmount> { new((TransactionType)999, 10m) }
            }
        },
        {
            "Attachment with an empty file name",
            ValidCreditCommand() with
            {
                NewAttachmentFiles = new List<AttachmentFile> { new("", "application/pdf", "/tmp/invoice.pdf") }
            }
        },
        {
            "Attachment with an empty content type",
            ValidCreditCommand() with
            {
                NewAttachmentFiles = new List<AttachmentFile> { new("invoice.pdf", "", "/tmp/invoice.pdf") }
            }
        },
        {
            "Attachment with an empty path",
            ValidCreditCommand() with
            {
                NewAttachmentFiles = new List<AttachmentFile> { new("invoice.pdf", "application/pdf", "") }
            }
        },
    };

    [Theory]
    [MemberData(nameof(InvalidCreditCommands))]
    public void It_should_reject_an_invalid_add_credit_transaction_command(
        string name, AddCreditTransactionCommand command)
    {
        var validator = new AddCreditTransactionCommandValidator();

        var result = validator.Validate(command);

        result.IsValid.Should().BeFalse($"expected '{name}' to be rejected");
    }

    [Fact]
    public void It_should_reject_an_add_debit_transaction_command_with_an_empty_counter_party()
    {
        var validator = new AddDebitTransactionCommandValidator();

        var result = validator.Validate(ValidDebitCommand() with { CounterPartyName = "" });

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void It_should_reject_an_add_debit_transaction_command_with_a_future_received_date_time()
    {
        var validator = new AddDebitTransactionCommandValidator();

        var result = validator.Validate(
            ValidDebitCommand() with { ReceivedDateTime = DateTimeOffset.Now.AddDays(1) });

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void It_should_reject_an_edit_transaction_command_with_an_empty_id()
    {
        var validator = new EditTransactionCommandValidator();

        var result = validator.Validate(ValidEditCommand() with { Id = Guid.Empty });

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void It_should_accept_a_valid_add_attachments_command()
    {
        var validator = new AddAttachmentsCommandValidator();

        var result = validator.Validate(
            new AddAttachmentsCommand(Guid.NewGuid(), ValidAttachments));

        result.IsValid.Should().BeTrue(string.Join("; ", result.Errors.Select(e => e.ErrorMessage)));
    }

    [Fact]
    public void It_should_reject_an_add_attachments_command_with_an_empty_transaction_id()
    {
        var validator = new AddAttachmentsCommandValidator();

        var result = validator.Validate(new AddAttachmentsCommand(Guid.Empty, ValidAttachments));

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void It_should_reject_an_add_attachments_command_with_an_invalid_attachment()
    {
        var validator = new AddAttachmentsCommandValidator();

        var result = validator.Validate(new AddAttachmentsCommand(
            Guid.NewGuid(),
            new List<AttachmentFile> { new("", "application/pdf", "/tmp/invoice.pdf") }));

        result.IsValid.Should().BeFalse();
    }
}
