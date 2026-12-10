using Commands.Handlers.Transaction.AddAttachments;

using Domain;
using Domain.Interfaces;

using AttachmentFile = Commands.Handlers.AttachmentFile;

using FluentAssertions;

using MediatR;

using Moq;

using Types;

using Xunit;

namespace Commands.Test.Transaction;

public class When_adding_attachments_to_a_transaction : IDisposable
{
    private readonly Mock<IFinancialYearRepository> _financialYearRepositoryMock = new();
    private readonly Mock<IAttachmentStorage> _attachmentStorageMock = new();
    private readonly AddAttachmentsHandler _sut;
    private readonly Domain.FinancialYear _financialYear = new(new DateTimeOffset(new DateTime(2024, 9, 1)));
    private readonly CreditTransaction _transaction;
    private readonly string _tempFilePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.pdf");
    private readonly byte[] _fileContents = { 1, 2, 3, 4, 5 };

    public When_adding_attachments_to_a_transaction()
    {
        _sut = new AddAttachmentsHandler(_financialYearRepositoryMock.Object, _attachmentStorageMock.Object);
        _transaction = new CreditTransaction(
            "ACME Corp", Guid.NewGuid(), 10m, DateTimeOffset.Now.AddDays(-1),
            "A description",
            new List<Domain.TransactionAttachment>(),
            null,
            new List<Domain.TransactionTypeAmount> { new(TransactionType.DebitDonation, 10m) });
        _financialYear.AddTransaction(_transaction);
        File.WriteAllBytes(_tempFilePath, _fileContents);
    }

    public void Dispose()
    {
        File.Delete(_tempFilePath);
    }

    [Fact]
    public async Task It_should_throw_when_no_financial_year_contains_the_transaction()
    {
        var command = new AddAttachmentsCommand(Guid.NewGuid(), new List<AttachmentFile>());

        var action = () => _sut.Handle(command, CancellationToken.None);

        (await action.Should().ThrowAsync<ArgumentException>())
            .WithParameterName("TransactionId");
    }

    [Fact]
    public async Task It_should_store_the_attachment_and_link_it_to_the_transaction()
    {
        _financialYearRepositoryMock
            .Setup(x => x.GetFinancialYearByTransactionId(_transaction.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_financialYear);
        var attachmentFile = new AttachmentFile("invoice.pdf", "application/pdf", _tempFilePath);
        var command = new AddAttachmentsCommand(_transaction.Id, new List<AttachmentFile> { attachmentFile });

        var result = await _sut.Handle(command, CancellationToken.None);

        result.Should().Be(Unit.Value);
        _attachmentStorageMock.Verify(x =>
            x.AddAsync(
                Path.Combine($"{_transaction.Id}", "invoice.pdf"),
                "application/pdf",
                It.Is<byte[]>(b => b.SequenceEqual(_fileContents)),
                It.IsAny<CancellationToken>()), Times.Once);
        _transaction.Attachments.Should().ContainSingle(a => a.Name == "invoice.pdf");
        _financialYearRepositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
