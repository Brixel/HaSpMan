using AutoMapper;

using FluentAssertions;

using Queries.BankAccounts;

using Web.Models;

using Xunit;

namespace Web.Test.Mappings;

public class BankAccountMappingTests
{
    private readonly IMapper _mapper = TestMapper.Create();

    [Fact]
    public void It_should_map_a_bank_account_to_a_bank_account_detail()
    {
        var bankAccount = new Domain.BankAccount("Main account", "BE68539007547034", "creator");

        var detail = _mapper.Map<BankAccountDetail>(bankAccount);

        detail.Id.Should().Be(bankAccount.Id);
        detail.Name.Should().Be("Main account");
        detail.AccountNumber.Should().Be("BE68539007547034");
    }

    [Fact]
    public void It_should_map_a_bank_account_with_totals_to_a_bank_account_detail_with_total()
    {
        var bankAccount = new Domain.BankAccount("Main account", "BE68539007547034", "creator");
        bankAccount.Totals = new Domain.Views.BankAccountTotals(150.75m, 12);

        var detail = _mapper.Map<BankAccountDetailWithTotal>(bankAccount);

        detail.Id.Should().Be(bankAccount.Id);
        detail.Name.Should().Be("Main account");
        detail.AccountNumber.Should().Be("BE68539007547034");
        detail.TotalAmount.Should().Be(150.75m);
        detail.NumberOfTransactions.Should().Be(12);
    }

    [Fact]
    public void It_should_default_totals_to_zero_when_the_bank_account_has_none()
    {
        var bankAccount = new Domain.BankAccount("Main account", "BE68539007547034", "creator");

        var detail = _mapper.Map<BankAccountDetailWithTotal>(bankAccount);

        detail.TotalAmount.Should().Be(0m);
        detail.NumberOfTransactions.Should().Be(0);
    }

    [Fact]
    public void It_should_map_a_bank_account_detail_to_a_bank_account_form()
    {
        var detail = new BankAccountDetail(Guid.NewGuid(), "Main account", "BE68539007547034");

        var form = _mapper.Map<BankAccountForm>(detail);

        form.Name.Should().Be("Main account");
        form.AccountNumber.Should().Be("BE68539007547034");
    }
}
