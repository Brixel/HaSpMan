using Commands.Handlers.Member.EditMember;

using Domain.Interfaces;

using FluentAssertions;

using Moq;

using Types;

using Xunit;

namespace Commands.Test.Member;

public class When_editing_a_member : IDisposable
{
    private readonly Mock<IMemberRepository> _memberRepositoryMock = new();
    private readonly TestHaSpManContext _dbContext = TestHaSpManContext.Create();
    private readonly EditMemberHandler _sut;
    private readonly Domain.Member _member;

    public When_editing_a_member()
    {
        _sut = new EditMemberHandler(_memberRepositoryMock.Object, _dbContext);
        _member = new Domain.Member(
            "Jane", "Doe",
            new Address("Main Street", "Antwerp", "Belgium", "2000", "1A"),
            20, "creator",
            email: "jane@example.com",
            phoneNumber: "+3212345678");
    }

    public void Dispose() => _dbContext.Dispose();

    private EditMemberCommand CreateCommand(
        Guid? id = null,
        string firstName = "Janet",
        string lastName = "Smith",
        Address? address = null,
        string email = "janet@example.com",
        string phoneNumber = "+3287654321",
        double membershipFee = 30) => new(
        Id: id ?? _member.Id,
        FirstName: firstName,
        LastName: lastName,
        Address: address ?? new Address("Other Street", "Ghent", "Belgium", "9000", "2B"),
        Email: email,
        PhoneNumber: phoneNumber,
        MembershipFee: membershipFee,
        MembershipExpiryDate: DateTimeOffset.Now.AddYears(1),
        PerformingUser: "admin");

    [Fact]
    public async Task It_should_throw_when_the_member_is_not_found()
    {
        var command = CreateCommand(id: Guid.NewGuid());

        var action = () => _sut.Handle(command, CancellationToken.None);

        (await action.Should().ThrowAsync<ArgumentException>())
            .WithMessage($"No member found by Id {command.Id}*");
    }

    [Fact]
    public async Task It_should_update_all_member_fields()
    {
        _memberRepositoryMock
            .Setup(x => x.GetById(_member.Id))
            .ReturnsAsync(_member);
        var command = CreateCommand();

        await _sut.Handle(command, CancellationToken.None);

        _member.FirstName.Should().Be("Janet");
        _member.LastName.Should().Be("Smith");
        _member.Email.Should().Be("janet@example.com");
        _member.PhoneNumber.Should().Be("+3287654321");
        _member.MembershipFee.Should().Be(30);
        _member.Address.Street.Should().Be("Other Street");
        _member.Address.City.Should().Be("Ghent");
        _memberRepositoryMock.Verify(x => x.Save(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task It_should_throw_when_another_member_with_the_same_email_exists()
    {
        var otherMember = new Domain.Member(
            "Other", "Person",
            new Address("Somewhere", "Brussels", "Belgium", "1000", "3C"),
            20, "creator",
            email: "janet@example.com",
            phoneNumber: "+3299999999");
        _dbContext.Members.Add(otherMember);
        _dbContext.SaveChanges();
        _memberRepositoryMock
            .Setup(x => x.GetById(_member.Id))
            .ReturnsAsync(_member);
        var command = CreateCommand(email: "janet@example.com");

        var action = () => _sut.Handle(command, CancellationToken.None);

        (await action.Should().ThrowAsync<InvalidOperationException>())
            .WithMessage("Can't add member with same email address as existing member");
        _member.Email.Should().Be("jane@example.com");
        _memberRepositoryMock.Verify(x => x.Save(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task It_should_allow_keeping_the_own_email_address()
    {
        _memberRepositoryMock
            .Setup(x => x.GetById(_member.Id))
            .ReturnsAsync(_member);
        var command = CreateCommand(email: "jane@example.com");

        await _sut.Handle(command, CancellationToken.None);

        _member.Email.Should().Be("jane@example.com");
        _memberRepositoryMock.Verify(x => x.Save(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task It_should_throw_when_another_member_with_the_same_name_and_address_exists()
    {
        var address = new Address("Other Street", "Ghent", "Belgium", "9000", "2B");
        var otherMember = new Domain.Member(
            "Janet", "Smith", address, 20, "creator",
            email: "somebody@example.com",
            phoneNumber: "+3211111111");
        _dbContext.Members.Add(otherMember);
        _dbContext.SaveChanges();
        _memberRepositoryMock
            .Setup(x => x.GetById(_member.Id))
            .ReturnsAsync(_member);
        var command = CreateCommand();

        var action = () => _sut.Handle(command, CancellationToken.None);

        (await action.Should().ThrowAsync<InvalidOperationException>())
            .WithMessage("Can't add member with same name and address as existing member");
        _memberRepositoryMock.Verify(x => x.Save(It.IsAny<CancellationToken>()), Times.Never);
    }
}
