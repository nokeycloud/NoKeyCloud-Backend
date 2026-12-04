using Moq;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Application.Features.Trash.RestoreTrash;

namespace noKeyCloud.Application.UnitTests.Features.Trash.RestoreTrash;

public class RestoreTrashTests
{
    private readonly Mock<ITrashRepository> _trashRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly RestoreTrashHandler _handler;

    public RestoreTrashTests()
    {
        _trashRepositoryMock = new Mock<ITrashRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();

        _handler = new RestoreTrashHandler(_trashRepositoryMock.Object, _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task Handle_WhenRepositorySucceeds_ShouldSaveOnceAndReturnSuccess()
    {
        var userId = Guid.NewGuid();
        var fileId = Guid.NewGuid();
        var folderId = Guid.NewGuid();
        Guid? targetFolderId = null;

        _trashRepositoryMock
            .Setup(r => r.Restore(
                userId,
                It.Is<IReadOnlyList<Guid>>(ids => ids.Contains(fileId)),
                It.Is<IReadOnlyList<Guid>>(ids => ids.Contains(folderId)),
                targetFolderId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(TrashOperationOutcome.Ok());

        var result = await _handler.Handle(
            new RestoreTrashCommand(userId, [fileId], [folderId], targetFolderId),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenRepositoryFails_ShouldReturnFailureAndNotSave()
    {
        _trashRepositoryMock
            .Setup(r => r.Restore(
                It.IsAny<Guid>(),
                It.IsAny<IReadOnlyList<Guid>>(),
                It.IsAny<IReadOnlyList<Guid>>(),
                It.IsAny<Guid?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(TrashOperationOutcome.Fail("Some files are not in the trash."));

        var result = await _handler.Handle(
            new RestoreTrashCommand(Guid.NewGuid(), [Guid.NewGuid()], [], null),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("Some files are not in the trash.", result.Error);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
