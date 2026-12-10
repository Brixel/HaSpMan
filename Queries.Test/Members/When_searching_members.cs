using FluentAssertions;

using Microsoft.EntityFrameworkCore;

using Queries.Enums;
using Queries.Members;
using Queries.Members.Handlers.SearchMembers;
using Queries.Members.ViewModels;

using Types;

using Xunit;

namespace Queries.Test.Members;

public class When_searching_members : IDisposable
{
    private readonly TestHaSpManContext _dbContext = TestHaSpManContext.Create();
    private readonly SearchMembersHandler _sut;

    private readonly Domain.Member _alice = new(
        "Alice", "Active",
        new Address("Main Street", "Antwerp", "Belgium", "2000", "1A"),
        20, "creator", email: "alice@example.com", phoneNumber: "+3211111111");

    private readonly Domain.Member _bob = new(
        "Bob", "Expired",
        new Address("Second Street", "Antwerp", "Belgium", "2000", "2B"),
        20, "creator",
        membershipExpiryDate: DateTimeOffset.Now.AddMonths(-1),
        email: "bob@example.com", phoneNumber: "+3222222222");

    private readonly Domain.Member _carol = new(
        "Carol", "Active",
        new Address("Third Street", "Ghent", "Belgium", "9000", "3C"),
        20, "creator", email: "", phoneNumber: "+3233333333");

    public When_searching_members()
    {
        _dbContext.Members.AddRange(_alice, _bob, _carol);
        _dbContext.SaveChanges();
        _sut = new SearchMembersHandler(_dbContext);
    }

    public void Dispose() => _dbContext.Dispose();

    private static SearchMembersQuery CreateQuery(
        string searchString = "",
        bool showActive = true,
        bool showInactive = true,
        int pageIndex = 0,
        int pageSize = 10,
        MemberSummaryOrderOption orderBy = MemberSummaryOrderOption.Name,
        SortDirection sortDirection = SortDirection.Ascending) =>
        new(searchString, showActive, showInactive, pageIndex, pageSize, orderBy, sortDirection);

    [Fact]
    public async Task It_should_return_all_members()
    {
        var result = await _sut.Handle(CreateQuery(), CancellationToken.None);

        result.Total.Should().Be(3);
        result.Items.Should().HaveCount(3);
    }

    [Fact]
    public async Task It_should_filter_by_a_search_string_on_the_first_name()
    {
        var result = await _sut.Handle(CreateQuery(searchString: "alice"), CancellationToken.None);

        result.Total.Should().Be(1);
        result.Items.Should().ContainSingle(m => m.Name == "Alice Active");
    }

    [Fact]
    public async Task It_should_filter_by_a_search_string_on_the_city()
    {
        var result = await _sut.Handle(CreateQuery(searchString: "ghent"), CancellationToken.None);

        result.Total.Should().Be(1);
        result.Items.Should().ContainSingle(m => m.Name == "Carol Active");
    }

    [Fact]
    public async Task It_should_filter_by_a_search_string_on_the_email_address()
    {
        var result = await _sut.Handle(CreateQuery(searchString: "bob@example.com"), CancellationToken.None);

        result.Total.Should().Be(1);
        result.Items.Should().ContainSingle(m => m.Name == "Bob Expired");
    }

    [Fact]
    public async Task It_should_return_only_active_members()
    {
        var result = await _sut.Handle(
            CreateQuery(showActive: true, showInactive: false), CancellationToken.None);

        result.Total.Should().Be(2);
        result.Items.Should().OnlyContain(m => m.IsActive);
    }

    [Fact]
    public async Task It_should_return_only_inactive_members()
    {
        var result = await _sut.Handle(
            CreateQuery(showActive: false, showInactive: true), CancellationToken.None);

        result.Total.Should().Be(1);
        result.Items.Should().ContainSingle(m => m.Name == "Bob Expired");
    }

    [Fact]
    public async Task It_should_paginate_the_results()
    {
        var firstPage = await _sut.Handle(CreateQuery(pageIndex: 0, pageSize: 2), CancellationToken.None);
        var secondPage = await _sut.Handle(CreateQuery(pageIndex: 1, pageSize: 2), CancellationToken.None);

        firstPage.Total.Should().Be(3);
        firstPage.Items.Should().HaveCount(2);
        secondPage.Items.Should().HaveCount(1);
        secondPage.Items.Should().NotIntersectWith(firstPage.Items!);
    }

    [Fact]
    public async Task It_should_order_by_name_ascending()
    {
        var result = await _sut.Handle(
            CreateQuery(orderBy: MemberSummaryOrderOption.Name, sortDirection: SortDirection.Ascending),
            CancellationToken.None);

        result.Items.Should().BeInAscendingOrder(m => m.Name);
    }

    [Fact]
    public async Task It_should_order_by_name_descending()
    {
        var result = await _sut.Handle(
            CreateQuery(orderBy: MemberSummaryOrderOption.Name, sortDirection: SortDirection.Descending),
            CancellationToken.None);

        result.Items.Should().BeInDescendingOrder(m => m.Name);
    }

    [Fact]
    public async Task It_should_map_the_members_to_summaries()
    {
        var result = await _sut.Handle(CreateQuery(searchString: "alice"), CancellationToken.None);

        var summary = result.Items.Should().ContainSingle().Subject;
        summary.Id.Should().Be(_alice.Id);
        summary.Address.Should().Be("Main Street 1A, 2000 Antwerp, Belgium");
        summary.Email.Should().Be("alice@example.com");
        summary.PhoneNumber.Should().Be("+3211111111");
        summary.IsActive.Should().BeTrue();
    }
}

public class When_checking_if_a_member_exists_by_email : IDisposable
{
    private readonly TestHaSpManContext _dbContext = TestHaSpManContext.Create();
    private readonly MemberExistsByEmail _sut;
    private readonly Domain.Member _member = new(
        "Jane", "Doe",
        new Address("Main Street", "Antwerp", "Belgium", "2000", "1A"),
        20, "creator", email: "jane@example.com", phoneNumber: "+3212345678");

    public When_checking_if_a_member_exists_by_email()
    {
        _dbContext.Members.Add(_member);
        _dbContext.SaveChanges();
        _sut = new MemberExistsByEmail(_dbContext);
    }

    public void Dispose() => _dbContext.Dispose();

    [Fact]
    public async Task It_should_return_true_when_a_member_with_the_email_exists()
    {
        var result = await _sut.Handle(
            new MemberExistsByEmailQuery("jane@example.com"), CancellationToken.None);

        result.Should().BeTrue();
    }

    [Fact]
    public async Task It_should_return_false_when_no_member_with_the_email_exists()
    {
        var result = await _sut.Handle(
            new MemberExistsByEmailQuery("other@example.com"), CancellationToken.None);

        result.Should().BeFalse();
    }

    [Fact]
    public async Task It_should_exclude_the_member_by_id()
    {
        var result = await _sut.Handle(
            new MemberExistsByEmailQuery("jane@example.com", ExcludeId: _member.Id), CancellationToken.None);

        result.Should().BeFalse();
    }

    [Fact]
    public async Task It_should_not_exclude_other_members_by_id()
    {
        var result = await _sut.Handle(
            new MemberExistsByEmailQuery("jane@example.com", ExcludeId: Guid.NewGuid()), CancellationToken.None);

        result.Should().BeTrue();
    }
}

public class When_checking_if_a_member_exists_by_name_and_address : IDisposable
{
    private readonly TestHaSpManContext _dbContext = TestHaSpManContext.Create();
    private readonly MemberExistsByNameAndAddress _sut;
    private readonly Domain.Member _member = new(
        "Jane", "Doe",
        new Address("Main Street", "Antwerp", "Belgium", "2000", "1A"),
        20, "creator", email: "jane@example.com", phoneNumber: "+3212345678");

    public When_checking_if_a_member_exists_by_name_and_address()
    {
        _dbContext.Members.Add(_member);
        _dbContext.SaveChanges();
        _sut = new MemberExistsByNameAndAddress(_dbContext);
    }

    public void Dispose() => _dbContext.Dispose();

    private static MemberExistsByNameAndAddressQuery CreateQuery(
        string firstName = "Jane",
        string lastName = "Doe",
        string street = "Main Street",
        string houseNumber = "1A",
        string city = "Antwerp",
        string zipCode = "2000",
        string country = "Belgium",
        Guid? excludeId = null) =>
        new(firstName, lastName, street, houseNumber, city, zipCode, country, excludeId);

    [Fact]
    public async Task It_should_return_true_when_the_member_exists()
    {
        var result = await _sut.Handle(CreateQuery(), CancellationToken.None);

        result.Should().BeTrue();
    }

    [Fact]
    public async Task It_should_return_false_when_the_address_differs()
    {
        var result = await _sut.Handle(CreateQuery(street: "Other Street"), CancellationToken.None);

        result.Should().BeFalse();
    }

    [Fact]
    public async Task It_should_return_false_when_the_name_differs()
    {
        var result = await _sut.Handle(CreateQuery(firstName: "Janet"), CancellationToken.None);

        result.Should().BeFalse();
    }
}
