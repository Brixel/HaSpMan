using Commands.Handlers.Member.DeleteMember;
using Commands.Handlers.Member.ExtendMembership;

using Domain.Interfaces;

using FluentAssertions;

using Moq;

using Xunit;

namespace Commands.Test.Member;

public class When_extending_a_membership
{
    private readonly Mock<IMemberRepository> _memberRepositoryMock = new();
    private readonly ExtendMembershipHandler _sut;

    public When_extending_a_membership()
    {
        _sut = new ExtendMembershipHandler(_memberRepositoryMock.Object);
    }

    [Fact]
    public async Task It_should_throw_when_the_member_is_not_found()
    {
        var command = new ExtendMembershipCommand(Guid.NewGuid(), DateTime.Now.AddYears(1), "admin");

        var action = () => _sut.Handle(command, CancellationToken.None);

        (await action.Should().ThrowAsync<ArgumentException>())
            .WithMessage($"No member found by Id {command.Id}*")
            .WithParameterName("Id");
    }

    [Fact]
    public async Task It_should_extend_the_membership_to_the_end_of_the_month()
    {
        var member = new Domain.Member(
            "Jane", "Doe",
            new Types.Address("Main Street", "Antwerp", "Belgium", "2000", "1A"),
            20, "creator",
            email: "jane@example.com");
        _memberRepositoryMock
            .Setup(x => x.GetById(member.Id))
            .ReturnsAsync(member);
        var requestedDate = new DateTime(2024, 6, 15);
        var command = new ExtendMembershipCommand(member.Id, requestedDate, "admin");

        await _sut.Handle(command, CancellationToken.None);

        member.MembershipExpiryDate!.Value.DateTime
            .Should().Be(new DateTime(2024, 6, 30, 23, 59, 59));
        member.AuditEvents.Should().Contain(e =>
            e.Description == $"Changed membership expiry date to {member.MembershipExpiryDate}"
            && e.PerformedBy == "admin");
        _memberRepositoryMock.Verify(x => x.Save(It.IsAny<CancellationToken>()), Times.Once);
    }
}

public class When_deleting_a_member
{
    private readonly Mock<IMemberRepository> _memberRepositoryMock = new();
    private readonly DeleteMemberHandler _sut;

    public When_deleting_a_member()
    {
        _sut = new DeleteMemberHandler(_memberRepositoryMock.Object);
    }

    [Fact]
    public async Task It_should_throw_when_the_member_is_not_found()
    {
        var command = new DeleteMemberCommand(Guid.NewGuid());

        var action = () => _sut.Handle(command, CancellationToken.None);

        (await action.Should().ThrowAsync<ArgumentException>())
            .WithMessage($"No member found by Id {command.Id}*");
    }

    [Fact]
    public async Task It_should_remove_the_member_and_save()
    {
        var member = new Domain.Member(
            "Jane", "Doe",
            new Types.Address("Main Street", "Antwerp", "Belgium", "2000", "1A"),
            20, "creator",
            email: "jane@example.com");
        _memberRepositoryMock
            .Setup(x => x.GetById(member.Id))
            .ReturnsAsync(member);
        var command = new DeleteMemberCommand(member.Id);

        await _sut.Handle(command, CancellationToken.None);

        _memberRepositoryMock.Verify(x => x.Remove(member), Times.Once);
        _memberRepositoryMock.Verify(x => x.Save(It.IsAny<CancellationToken>()), Times.Once);
    }
}
