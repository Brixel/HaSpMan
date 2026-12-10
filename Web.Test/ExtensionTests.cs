using System.Security.Claims;

using FluentAssertions;

using Queries.Transactions.ViewModels;

using Types;

using Web.Extensions;
using Web.Pages.Transactions;

using Xunit;

using TransactionType = Queries.Transactions.ViewModels.TransactionType;

namespace Web.Test;

public class ClaimsPrincipalExtensionTests
{
    [Fact]
    public void It_should_return_the_standard_name_claim_when_present()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.Name, "Jane Doe") }));

        principal.GetName().Should().Be("Jane Doe");
    }

    [Fact]
    public void It_should_fall_back_to_the_custom_name_claim()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(CustomClaimTypes.Name, "Jane Doe") }));

        principal.GetName().Should().Be("Jane Doe");
    }

    [Fact]
    public void It_should_prefer_the_standard_name_claim_over_the_custom_one()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            new[]
            {
                new Claim(CustomClaimTypes.Name, "Custom Name"),
                new Claim(ClaimTypes.Name, "Standard Name")
            }));

        principal.GetName().Should().Be("Standard Name");
    }

    [Fact]
    public void It_should_return_null_when_no_name_claim_is_present()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.Email, "jane@example.com") }));

        principal.GetName().Should().BeNull();
    }
}

public class TransactionTypeGroupExtensionTests
{
    [Fact]
    public void It_should_return_all_debit_transaction_types_for_the_debit_group()
    {
        var transactionTypes = TransactionTypeGroup.Debit.GetScopedTransactionTypes();

        transactionTypes.Should().BeEquivalentTo(new List<Types.TransactionType>
        {
            Types.TransactionType.DebitWorkshopFee,
            Types.TransactionType.DebitDonation,
            Types.TransactionType.DebitMemberFee,
            Types.TransactionType.InternalBank,
            Types.TransactionType.DebitSaleConsumables,
            Types.TransactionType.DebitSaleGoodsAndServices,
            Types.TransactionType.DebitRefund
        });
    }

    [Fact]
    public void It_should_return_all_credit_transaction_types_for_the_credit_group()
    {
        var transactionTypes = TransactionTypeGroup.Credit.GetScopedTransactionTypes();

        transactionTypes.Should().BeEquivalentTo(new List<Types.TransactionType>
        {
            Types.TransactionType.CreditAcquisitionConsumables,
            Types.TransactionType.CreditAcquisitionGoodsAndServices,
            Types.TransactionType.CreditBankCosts,
            Types.TransactionType.CreditFixedCosts,
            Types.TransactionType.InternalBank
        });
    }

    [Fact]
    public void It_should_order_the_transaction_types_by_description()
    {
        var debitTypes = TransactionTypeGroup.Debit.GetScopedTransactionTypes();

        debitTypes.Select(t => t.GetDescription()).Should().BeInAscendingOrder();
        debitTypes.First().Should().Be(Types.TransactionType.DebitDonation);
        debitTypes.Last().Should().Be(Types.TransactionType.DebitWorkshopFee);
    }

    [Fact]
    public void It_should_include_internal_bank_in_both_groups()
    {
        TransactionTypeGroup.Debit.GetScopedTransactionTypes()
            .Should().Contain(Types.TransactionType.InternalBank);
        TransactionTypeGroup.Credit.GetScopedTransactionTypes()
            .Should().Contain(Types.TransactionType.InternalBank);
    }
}

public class ViewModelExtensionTests
{
    private static TransactionDetail CreateDetail(TransactionType transactionType) => new(
        Guid.NewGuid(), "A description", "ACME Corp", null, Guid.NewGuid(), 10m,
        DateTimeOffset.Now.AddDays(-1),
        new List<Queries.Transactions.ViewModels.TransactionTypeAmount>(),
        new List<Queries.Transactions.ViewModels.TransactionAttachment>(),
        transactionType,
        ReadOnly: false);

    private static TransactionSummary CreateSummary(TransactionType transactionType) => new(
        Guid.NewGuid(), "ACME Corp", Guid.NewGuid(), 10m,
        DateTimeOffset.Now.AddDays(-1), DateTimeOffset.Now, null, "A description",
        new List<Queries.Transactions.ViewModels.TransactionTypeAmount>(),
        ReadOnly: false,
        transactionType);

    [Theory]
    [InlineData(TransactionType.Credit, TransactionTypeGroup.Credit)]
    [InlineData(TransactionType.Debit, TransactionTypeGroup.Debit)]
    public void It_should_determine_the_group_of_a_transaction_detail(
        TransactionType transactionType, TransactionTypeGroup expectedGroup)
    {
        var detail = CreateDetail(transactionType);

        detail.GetTransactionTypeGroup().Should().Be(expectedGroup);
    }

    [Theory]
    [InlineData(TransactionType.Credit, TransactionTypeGroup.Credit)]
    [InlineData(TransactionType.Debit, TransactionTypeGroup.Debit)]
    public void It_should_determine_the_group_of_a_transaction_summary(
        TransactionType transactionType, TransactionTypeGroup expectedGroup)
    {
        var summary = CreateSummary(transactionType);

        summary.GetTransactionTypeGroup().Should().Be(expectedGroup);
    }
}
