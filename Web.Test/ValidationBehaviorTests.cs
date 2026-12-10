using FluentAssertions;

using FluentValidation;
using FluentValidation.Results;

using MediatR;

using Moq;

using Xunit;

namespace Web.Test;

public class ValidationBehaviorTests
{
    public record TestRequest(string Name) : IRequest<string>;

    private static ValidationBehavior<TestRequest, string> CreateSut(
        params IValidator<TestRequest>[] validators) =>
        new(validators);

    [Fact]
    public async Task It_should_call_the_next_handler_when_no_validators_are_registered()
    {
        var sut = CreateSut();
        var nextCalled = false;

        var result = await sut.Handle(
            new TestRequest("Jane"),
            (ct) => { nextCalled = true; return Task.FromResult("handled"); },
            CancellationToken.None);

        result.Should().Be("handled");
        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task It_should_call_the_next_handler_when_all_validators_pass()
    {
        var validatorMock = new Mock<IValidator<TestRequest>>();
        validatorMock
            .Setup(v => v.Validate(It.IsAny<TestRequest>()))
            .Returns(new ValidationResult());
        var sut = CreateSut(validatorMock.Object);
        var nextCalled = false;

        var result = await sut.Handle(
            new TestRequest("Jane"),
            (ct) => { nextCalled = true; return Task.FromResult("handled"); },
            CancellationToken.None);

        result.Should().Be("handled");
        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task It_should_not_call_the_next_handler_when_validation_fails()
    {
        var validatorMock = new Mock<IValidator<TestRequest>>();
        validatorMock
            .Setup(v => v.Validate(It.IsAny<TestRequest>()))
            .Returns(new ValidationResult(new[] { new ValidationFailure("Name", "Name is required") }));
        var sut = CreateSut(validatorMock.Object);
        var nextCalled = false;

        var action = () => sut.Handle(
            new TestRequest(""),
            (ct) => { nextCalled = true; return Task.FromResult("handled"); },
            CancellationToken.None);

        var exception = await action.Should().ThrowAsync<ValidationException>();
        nextCalled.Should().BeFalse();
        exception.And.Errors.Should().ContainSingle(f =>
            f.PropertyName == "Name" && f.ErrorMessage == "Name is required");
    }

    [Fact]
    public async Task It_should_aggregate_failures_from_all_validators()
    {
        var firstValidator = new Mock<IValidator<TestRequest>>();
        firstValidator
            .Setup(v => v.Validate(It.IsAny<TestRequest>()))
            .Returns(new ValidationResult(new[] { new ValidationFailure("Name", "Name is required") }));
        var secondValidator = new Mock<IValidator<TestRequest>>();
        secondValidator
            .Setup(v => v.Validate(It.IsAny<TestRequest>()))
            .Returns(new ValidationResult(new[]
            {
                new ValidationFailure("Name", "Name is too short"),
                new ValidationFailure("Age", "Age is required")
            }));
        var sut = CreateSut(firstValidator.Object, secondValidator.Object);

        var action = () => sut.Handle(
            new TestRequest(""),
            (ct) => Task.FromResult("handled"),
            CancellationToken.None);

        var exception = await action.Should().ThrowAsync<ValidationException>();
        exception.And.Errors.Should().HaveCount(3)
            .And.Contain(f => f.ErrorMessage == "Name is required")
            .And.Contain(f => f.ErrorMessage == "Name is too short")
            .And.Contain(f => f.ErrorMessage == "Age is required");
    }

    [Fact]
    public async Task It_should_validate_the_request_that_was_sent()
    {
        var validatorMock = new Mock<IValidator<TestRequest>>();
        validatorMock
            .Setup(v => v.Validate(It.IsAny<TestRequest>()))
            .Returns(new ValidationResult());
        var sut = CreateSut(validatorMock.Object);
        var request = new TestRequest("Jane");

        await sut.Handle(request, (ct) => Task.FromResult("handled"), CancellationToken.None);

        validatorMock.Verify(v => v.Validate(request), Times.Once);
    }
}
