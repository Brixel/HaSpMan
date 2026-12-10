using Domain.Test.FakerGenerators;

using FluentAssertions;

using Types;

using Xunit;

namespace Domain.Test.FinancialYear;

public class When_creating_a_financial_year
{
    [Fact]
    public void It_should_end_one_day_short_of_a_year_later()
    {
        var startDate = new DateTimeOffset(new DateTime(2023, 9, 1));

        var financialYear = new Domain.FinancialYear(startDate);

        financialYear.StartDate.Should().Be(startDate);
        financialYear.EndDate.Should().Be(new DateTimeOffset(new DateTime(2024, 8, 31)));
    }

    [Fact]
    public void It_should_not_be_closed()
    {
        var financialYear = FakerGenerator.FinancialYear.Generate();

        financialYear.IsClosed.Should().BeFalse();
    }

    [Fact]
    public void It_should_have_no_transactions()
    {
        var financialYear = FakerGenerator.FinancialYear.Generate();

        financialYear.Transactions.Should().BeEmpty();
    }

    [Theory]
    [InlineData(2023, 2024)]
    [InlineData(2021, 2022)]
    public void It_should_name_the_year_after_its_start_and_end_years(int startYear, int endYear)
    {
        var financialYear = new Domain.FinancialYear(new DateTimeOffset(new DateTime(startYear, 9, 1)));

        financialYear.Name.Should().Be($"{startYear} - {endYear}");
    }
}

public class When_adding_a_transaction_to_a_financial_year
{
    [Fact]
    public void It_should_add_the_transaction()
    {
        var financialYear = FakerGenerator.FinancialYear.Generate();
        var transaction = FakerGenerator.CreditTransaction.Generate();

        financialYear.AddTransaction(transaction);

        financialYear.Transactions.Should().Contain(transaction);
    }

    [Fact]
    public void It_should_throw_when_the_financial_year_is_closed()
    {
        var financialYear = FakerGenerator.FinancialYear.Generate();
        financialYear.Close();
        var transaction = FakerGenerator.CreditTransaction.Generate();

        var action = () => financialYear.AddTransaction(transaction);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("Financial year is closed");
    }
}

public class When_closing_a_financial_year_twice
{
    [Fact]
    public void It_should_throw_when_the_financial_year_is_already_closed()
    {
        var financialYear = FakerGenerator.FinancialYear.Generate();
        financialYear.Close();

        var action = () => financialYear.Close();

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("Financial year is already closed");
    }
}

public class When_changing_a_transaction_in_a_financial_year
{
    private readonly Domain.FinancialYear _financialYear;
    private readonly CreditTransaction _transaction;

    public When_changing_a_transaction_in_a_financial_year()
    {
        _financialYear = new Domain.FinancialYear(new DateTimeOffset(new DateTime(2023, 9, 1)));
        _transaction = new CreditTransaction(
            "ACME Corp", Guid.NewGuid(), 10m,
            new DateTimeOffset(new DateTime(2023, 10, 1)),
            "A description",
            new List<TransactionAttachment>(),
            null,
            new List<TransactionTypeAmount> { new(TransactionType.DebitDonation, 10m) });
        _financialYear.AddTransaction(_transaction);
    }

    [Fact]
    public void It_should_change_the_transaction()
    {
        var memberId = Guid.NewGuid();
        var bankAccountId = Guid.NewGuid();
        var receivedDateTime = new DateTimeOffset(new DateTime(2023, 11, 15));
        var typeAmounts = new List<TransactionTypeAmount>
        {
            new(TransactionType.DebitDonation, 12m),
            new(TransactionType.DebitRefund, 3m)
        };

        _financialYear.ChangeTransaction(
            _transaction.Id, "New counter party", memberId, bankAccountId,
            receivedDateTime, typeAmounts, "A new description");

        _transaction.CounterPartyName.Should().Be("New counter party");
        _transaction.MemberId.Should().Be(memberId);
        _transaction.BankAccountId.Should().Be(bankAccountId);
        _transaction.ReceivedDateTime.Should().Be(receivedDateTime);
        _transaction.Amount.Should().Be(15m);
        _transaction.TransactionTypeAmounts.Should().BeEquivalentTo(typeAmounts);
        _transaction.Description.Should().Be("A new description");
    }

    [Fact]
    public void It_should_throw_when_the_transaction_is_not_part_of_the_financial_year()
    {
        var action = () => _financialYear.ChangeTransaction(
            Guid.NewGuid(), "New counter party", null, Guid.NewGuid(),
            DateTimeOffset.Now, new List<TransactionTypeAmount>(), "A new description");

        action.Should().Throw<InvalidOperationException>();
    }
}
