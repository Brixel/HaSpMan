using AutoMapper;

using Domain;

using FluentAssertions;

using Queries.Members.ViewModels;
using Queries.Transactions.ViewModels;

using Types;

using Xunit;

using TransactionType = Queries.Transactions.ViewModels.TransactionType;

namespace Queries.Test;

public class MappingTests
{
    [Fact]
    public void AutoMapperAssertions()
    {
        var mapper = TestHaSpManContext.CreateMapper();

        mapper.ConfigurationProvider.AssertConfigurationIsValid();
    }
}

public class MemberMappingTests
{
    private readonly IMapper _mapper = TestHaSpManContext.CreateMapper();

    [Fact]
    public void It_should_map_a_member_to_a_member_summary()
    {
        var member = new Domain.Member(
            "Jane", "Doe",
            new Address("Main Street", "Antwerp", "Belgium", "2000", "1A"),
            20, "creator",
            email: "jane@example.com",
            phoneNumber: "+3212345678");

        var summary = _mapper.Map<MemberSummary>(member);

        summary.Id.Should().Be(member.Id);
        summary.Name.Should().Be("Jane Doe");
        summary.Address.Should().Be("Main Street 1A, 2000 Antwerp, Belgium");
        summary.Email.Should().Be("jane@example.com");
        summary.PhoneNumber.Should().Be("+3212345678");
        summary.IsActive.Should().BeTrue();
        summary.MembershipExpiryDate.Should().BeNull();
    }

    [Fact]
    public void It_should_map_an_inactive_member_to_an_inactive_member_summary()
    {
        var member = new Domain.Member(
            "Jane", "Doe",
            new Address("Main Street", "Antwerp", "Belgium", "2000", "1A"),
            20, "creator",
            membershipExpiryDate: DateTimeOffset.Now.AddMonths(-1),
            email: "jane@example.com");

        var summary = _mapper.Map<MemberSummary>(member);

        summary.IsActive.Should().BeFalse();
        summary.MembershipExpiryDate.Should().NotBeNull();
    }

    [Fact]
    public void It_should_map_a_member_to_a_member_detail()
    {
        var member = new Domain.Member(
            "Jane", "Doe",
            new Address("Main Street", "Antwerp", "Belgium", "2000", "1A"),
            20, "creator",
            membershipExpiryDate: DateTimeOffset.Now.AddYears(1),
            email: "jane@example.com",
            phoneNumber: "+3212345678");

        var detail = _mapper.Map<MemberDetail>(member);

        detail.Id.Should().Be(member.Id);
        detail.FirstName.Should().Be("Jane");
        detail.LastName.Should().Be("Doe");
        detail.Address.Should().Be(member.Address);
        detail.Email.Should().Be("jane@example.com");
        detail.PhoneNumber.Should().Be("+3212345678");
        detail.MembershipFee.Should().Be(20);
        detail.MembershipExpiryDate.Should().Be(member.MembershipExpiryDate);
    }
}

public class TransactionMappingTests
{
    private readonly IMapper _mapper = TestHaSpManContext.CreateMapper();

    private static DebitTransaction CreateTransaction() => new(
        "ACME Corp", Guid.NewGuid(), 15m, DateTimeOffset.Now.AddDays(-1),
        "A description",
        new List<Domain.TransactionAttachment> { new(Guid.NewGuid(), "invoice.pdf") },
        null,
        new List<Domain.TransactionTypeAmount>
        {
            new(Types.TransactionType.DebitDonation, 10m),
            new(Types.TransactionType.DebitRefund, 5m)
        });

    [Fact]
    public void It_should_map_a_credit_transaction_to_a_credit_transaction_summary()
    {
        var transaction = new CreditTransaction(
            "ACME Corp", Guid.NewGuid(), 20m, DateTimeOffset.Now.AddDays(-1),
            "A description", new List<Domain.TransactionAttachment>(), null,
            new List<Domain.TransactionTypeAmount> { new(Types.TransactionType.CreditBankCosts, 20m) });

        var summary = _mapper.Map<TransactionSummary>(transaction);

        summary.Id.Should().Be(transaction.Id);
        summary.CounterPartyName.Should().Be("ACME Corp");
        summary.BankAccountId.Should().Be(transaction.BankAccountId);
        summary.Amount.Should().Be(20m);
        summary.ReceivedDateTime.Should().Be(transaction.ReceivedDateTime);
        summary.DateFiled.Should().Be(transaction.DateFiled);
        summary.MemberId.Should().BeNull();
        summary.Description.Should().Be("A description");
        summary.TransactionType.Should().Be(TransactionType.Credit);
        summary.ReadOnly.Should().BeFalse();
    }

    [Fact]
    public void It_should_map_a_debit_transaction_to_a_debit_transaction_summary()
    {
        var transaction = CreateTransaction();

        var summary = _mapper.Map<TransactionSummary>(transaction);

        summary.TransactionType.Should().Be(TransactionType.Debit);
        summary.Amount.Should().Be(15m);
    }

    [Fact]
    public void It_should_map_a_transaction_to_a_transaction_detail()
    {
        var transaction = CreateTransaction();

        var detail = _mapper.Map<TransactionDetail>(transaction);

        detail.Id.Should().Be(transaction.Id);
        detail.CounterPartyName.Should().Be("ACME Corp");
        detail.BankAccountId.Should().Be(transaction.BankAccountId);
        detail.MemberId.Should().BeNull();
        detail.Amount.Should().Be(15m);
        detail.ReceivedDateTime.Should().Be(transaction.ReceivedDateTime);
        detail.Description.Should().Be("A description");
        detail.TransactionType.Should().Be(TransactionType.Debit);
        detail.ReadOnly.Should().BeFalse();
        detail.TransactionTypeAmounts.Should().BeEquivalentTo(
            new List<Queries.Transactions.ViewModels.TransactionTypeAmount>
            {
                new(Types.TransactionType.DebitDonation, 10m),
                new(Types.TransactionType.DebitRefund, 5m)
            });
        detail.TransactionAttachments.Should().ContainSingle(a =>
            a.Name == "invoice.pdf"
            && a.FullPath == transaction.Attachments.Single().FullPath);
    }

    [Fact]
    public void It_should_map_a_read_only_transaction_to_a_read_only_transaction_detail()
    {
        var transaction = CreateTransaction();
        transaction.SetAsReadOnly();

        var detail = _mapper.Map<TransactionDetail>(transaction);

        detail.ReadOnly.Should().BeTrue();
    }
}
