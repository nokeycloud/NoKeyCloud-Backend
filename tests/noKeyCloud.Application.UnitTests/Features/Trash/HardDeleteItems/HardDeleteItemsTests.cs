using Moq;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Application.Features.Trash.HardDeleteItems;

namespace noKeyCloud.Application.UnitTests.Features.Trash.HardDeleteItems;

public class HardDeleteItemsTests
{
    private readonly Mock<ITrashRepository> _trashRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly HardDeleteItemsHandler _handler;

    public HardDeleteItemsTests()
    {
        _trashRepositoryMock = new Mock<ITrashRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();

        _handler = new HardDeleteItemsHandler(_trashRepositoryMock.Object, _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task Handle_WhenRepositorySucceeds_ShouldSaveOnceAndReturnSuccess()
    {
        var userId = Guid.NewGuid();
        var fileId = Guid.NewGuid();
        var folderId = Guid.NewGuid();

        _trashRepositoryMock
            .Setup(r => r.HardDelete(
                userId,
                It.Is<IReadOnlyList<Guid>>(ids => ids.Contains(fileId)),
                It.Is<IReadOnlyList<Guid>>(ids => ids.Contains(folderId)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(TrashOperationOutcome.Ok());

        var result = await _handler.Handle(
            new HardDeleteItemsCommand(userId, [fileId], [folderId]),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenStorageDeleteFails_ShouldReturnFailureAndNotSave()
    {
        _trashRepositoryMock
            .Setup(r => r.HardDelete(
                It.IsAny<Guid>(),
                It.IsAny<IReadOnlyList<Guid>>(),
                It.IsAny<IReadOnlyList<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(TrashOperationOutcome.Fail("The file content could not be deleted. Try again later."));

        var result = await _handler.Handle(
            new HardDeleteItemsCommand(Guid.NewGuid(), [Guid.NewGuid()], []),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("The file content could not be deleted. Try again later.", result.Error);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
