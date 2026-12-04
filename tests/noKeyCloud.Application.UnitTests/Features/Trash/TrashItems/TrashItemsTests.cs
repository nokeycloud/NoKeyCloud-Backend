using Moq;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Application.Features.Trash.TrashItems;

namespace noKeyCloud.Application.UnitTests.Features.Trash.TrashItems;

public class TrashItemsTests
{
    private readonly Mock<ITrashRepository> _trashRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly TrashItemsHandler _handler;

    public TrashItemsTests()
    {
        _trashRepositoryMock = new Mock<ITrashRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();

        _handler = new TrashItemsHandler(_trashRepositoryMock.Object, _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task Handle_WhenRepositorySucceeds_ShouldSaveOnceAndReturnSuccess()
    {
        var userId = Guid.NewGuid();
        var fileId = Guid.NewGuid();
        var folderId = Guid.NewGuid();

        _trashRepositoryMock
            .Setup(r => r.MoveToTrash(
                userId,
                It.Is<IReadOnlyList<Guid>>(ids => ids.Contains(fileId)),
                It.Is<IReadOnlyList<Guid>>(ids => ids.Contains(folderId)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(TrashOperationOutcome.Ok());

        var result = await _handler.Handle(
            new TrashItemsCommand([fileId], [folderId], userId),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenRepositoryFails_ShouldReturnFailureAndNotSave()
    {
        var userId = Guid.NewGuid();

        _trashRepositoryMock
            .Setup(r => r.MoveToTrash(
                It.IsAny<Guid>(),
                It.IsAny<IReadOnlyList<Guid>>(),
                It.IsAny<IReadOnlyList<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(TrashOperationOutcome.Fail("Folder not found."));

        var result = await _handler.Handle(
            new TrashItemsCommand([Guid.NewGuid()], [], userId),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("Folder not found.", result.Error);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WithNoIds_ShouldReturnFailureAndNotSave()
    {
        _trashRepositoryMock
            .Setup(r => r.MoveToTrash(
                It.IsAny<Guid>(),
                It.IsAny<IReadOnlyList<Guid>>(),
                It.IsAny<IReadOnlyList<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(TrashOperationOutcome.Fail("No file or folder ids provided."));

        var result = await _handler.Handle(
            new TrashItemsCommand([], [], Guid.NewGuid()),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("No file or folder ids provided.", result.Error);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
