using FluentAssertions;

using Domain;

using Queries.Members.Handlers.AutocompleteMember;
using Queries.Members.Handlers.GetMemberById;
using Queries.Members.ViewModels;

using Types;

using Xunit;

namespace Queries.Test.Members;

public class When_autocompleting_a_counterparty : IDisposable
{
    private readonly TestHaSpManContext _dbContext = TestHaSpManContext.Create();
    private readonly AutocompleteCounterpartyHandler _sut;

    private readonly Domain.Member _alice = new(
        "Alice", "Active",
        new Address("Main Street", "Antwerp", "Belgium", "2000", "1A"),
        20, "creator", email: "alice@example.com", phoneNumber: "+3211111111");

    private readonly CreditTransaction _acmeTransaction = new(
        "ACME Corp", Guid.NewGuid(), 10m, DateTimeOffset.Now.AddDays(-1),
        "A description", new List<Domain.TransactionAttachment>(), null,
        new List<Domain.TransactionTypeAmount> { new(TransactionType.CreditBankCosts, 10m) });

    public When_autocompleting_a_counterparty()
    {
        var financialYear = new Domain.FinancialYear(new DateTimeOffset(new DateTime(2024, 9, 1)));
        financialYear.AddTransaction(_acmeTransaction);
        // A transaction linked to a member should not be offered as a counterparty
        financialYear.AddTransaction(new CreditTransaction(
            "Linked Member Transaction", Guid.NewGuid(), 10m, DateTimeOffset.Now.AddDays(-1),
            "A description", new List<Domain.TransactionAttachment>(), Guid.NewGuid(),
            new List<Domain.TransactionTypeAmount> { new(TransactionType.CreditBankCosts, 10m) }));
        _dbContext.Members.Add(_alice);
        _dbContext.FinancialYears.Add(financialYear);
        _dbContext.SaveChanges();
        _sut = new AutocompleteCounterpartyHandler(_dbContext);
    }

    public void Dispose() => _dbContext.Dispose();

    [Fact]
    public async Task It_should_find_members_when_searching_members()
    {
        var result = await _sut.Handle(
            new AutocompleteCounterpartyQuery("ali", IsMemberSearch: true), CancellationToken.None);

        result.Counterparties.Should().ContainSingle(c =>
            c.Name == "Alice Active"
            && c.MemberId == _alice.Id);
    }

    [Fact]
    public async Task It_should_find_counterparties_from_transactions_without_a_member()
    {
        var result = await _sut.Handle(
            new AutocompleteCounterpartyQuery("acme", IsMemberSearch: false), CancellationToken.None);

        result.Counterparties.Should().Contain(c => c.Name == "ACME Corp");
        result.Counterparties.Should().NotContain(c => c.Name == "Linked Member Transaction");
    }

    [Fact]
    public async Task It_should_prepend_the_search_string_when_no_exact_match_exists()
    {
        var result = await _sut.Handle(
            new AutocompleteCounterpartyQuery("ac", IsMemberSearch: false), CancellationToken.None);

        result.Counterparties.First().Name.Should().Be("ac");
        result.Counterparties.Should().Contain(c => c.Name == "ACME Corp");
    }

    [Fact]
    public async Task It_should_not_prepend_the_search_string_when_an_exact_match_exists()
    {
        var result = await _sut.Handle(
            new AutocompleteCounterpartyQuery("ACME Corp", IsMemberSearch: false), CancellationToken.None);

        result.Counterparties.Should().ContainSingle(c => c.Name == "ACME Corp");
    }
}

public class When_getting_a_member_by_id : IDisposable
{
    private readonly TestHaSpManContext _dbContext = TestHaSpManContext.Create();
    private readonly GetMemberByIdHandler _sut;
    private readonly Domain.Member _member = new(
        "Jane", "Doe",
        new Address("Main Street", "Antwerp", "Belgium", "2000", "1A"),
        20, "creator",
        membershipExpiryDate: DateTimeOffset.Now.AddYears(1),
        email: "jane@example.com",
        phoneNumber: "+3212345678");

    public When_getting_a_member_by_id()
    {
        _dbContext.Members.Add(_member);
        _dbContext.SaveChanges();
        _sut = new GetMemberByIdHandler(TestHaSpManContext.CreateMapper(), _dbContext);
    }

    public void Dispose() => _dbContext.Dispose();

    [Fact]
    public async Task It_should_return_the_member_detail()
    {
        var result = await _sut.Handle(
            new GetMemberByIdQuery(_member.Id), CancellationToken.None);

        result.Id.Should().Be(_member.Id);
        result.FirstName.Should().Be("Jane");
        result.LastName.Should().Be("Doe");
        result.Address.Should().Be(_member.Address);
        result.Email.Should().Be("jane@example.com");
        result.PhoneNumber.Should().Be("+3212345678");
        result.MembershipFee.Should().Be(20);
    }

    [Fact]
    public async Task It_should_throw_when_the_member_does_not_exist()
    {
        var action = () => _sut.Handle(
            new GetMemberByIdQuery(Guid.NewGuid()), CancellationToken.None);

        await action.Should().ThrowAsync<InvalidOperationException>();
    }
}
