using Commands.Handlers.Member.AddMember;

using Domain.Interfaces;

using FluentAssertions;

using Microsoft.EntityFrameworkCore;

using Moq;

using Types;

using Xunit;

namespace Commands.Test.Member;

public class When_adding_a_member : IDisposable
{
    private readonly Mock<IMemberRepository> _memberRepositoryMock = new();
    private readonly TestHaSpManContext _dbContext = TestHaSpManContext.Create();
    private readonly AddMemberHandler _sut;

    public When_adding_a_member()
    {
        _sut = new AddMemberHandler(_memberRepositoryMock.Object, _dbContext);
    }

    public void Dispose() => _dbContext.Dispose();

    private static AddMemberCommand CreateCommand(
        string firstName = "Jane",
        string lastName = "Doe",
        Address? address = null,
        string email = "jane@example.com") => new(
        FirstName: firstName,
        LastName: lastName,
        Address: address ?? new Address("Main Street", "Antwerp", "Belgium", "2000", "1A"),
        Email: email,
        PhoneNumber: "+3212345678",
        MembershipFee: 20,
        MembershipExpiryDate: DateTimeOffset.Now.AddYears(1),
        PerformingUser: "admin");

    private void Seed(params Domain.Member[] members)
    {
        _dbContext.Members.AddRange(members);
        _dbContext.SaveChanges();
    }

    [Fact]
    public async Task It_should_add_the_member_and_return_its_id()
    {
        var command = CreateCommand();

        var result = await _sut.Handle(command, CancellationToken.None);

        result.Should().NotBeEmpty();
        _memberRepositoryMock.Verify(x =>
            x.Add(It.Is<Domain.Member>(m =>
                m.FirstName == "Jane"
                && m.LastName == "Doe"
                && m.Email == "jane@example.com"
                && m.PhoneNumber == "+3212345678"
                && m.Address.Street == "Main Street"
                && m.Address.City == "Antwerp")));
        _memberRepositoryMock.Verify(x => x.Save(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task It_should_throw_when_a_member_with_the_same_email_already_exists()
    {
        Seed(new Domain.Member(
            "Jane", "Doe",
            new Address("Main Street", "Antwerp", "Belgium", "2000", "1A"),
            20, "creator",
            email: "jane@example.com",
            phoneNumber: "+3212345678"));
        var command = CreateCommand(firstName: "Other", lastName: "Person", email: "jane@example.com");

        var action = () => _sut.Handle(command, CancellationToken.None);

        (await action.Should().ThrowAsync<InvalidOperationException>())
            .WithMessage("Can't add member with same email address as existing member");
        _memberRepositoryMock.Verify(x => x.Add(It.IsAny<Domain.Member>()), Times.Never);
        _memberRepositoryMock.Verify(x => x.Save(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task It_should_throw_when_a_member_with_the_same_name_and_address_already_exists()
    {
        var address = new Address("Main Street", "Antwerp", "Belgium", "2000", "1A");
        Seed(new Domain.Member(
            "Jane", "Doe", address, 20, "creator",
            email: "jane@example.com",
            phoneNumber: "+3212345678"));
        var command = CreateCommand(email: "different@example.com");

        var action = () => _sut.Handle(command, CancellationToken.None);

        (await action.Should().ThrowAsync<InvalidOperationException>())
            .WithMessage("Can't add member with same name and address as existing member");
        _memberRepositoryMock.Verify(x => x.Add(It.IsAny<Domain.Member>()), Times.Never);
        _memberRepositoryMock.Verify(x => x.Save(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task It_should_allow_a_member_with_a_different_email_and_address()
    {
        var address = new Address("Main Street", "Antwerp", "Belgium", "2000", "1A");
        Seed(new Domain.Member(
            "Jane", "Doe", address, 20, "creator",
            email: "jane@example.com",
            phoneNumber: "+3212345678"));
        var command = CreateCommand(
            firstName: "Other",
            lastName: "Person",
            address: new Address("Other Street", "Ghent", "Belgium", "9000", "2B"),
            email: "other@example.com");

        var result = await _sut.Handle(command, CancellationToken.None);

        result.Should().NotBeEmpty();
        _memberRepositoryMock.Verify(x => x.Add(It.IsAny<Domain.Member>()), Times.Once);
    }
}
