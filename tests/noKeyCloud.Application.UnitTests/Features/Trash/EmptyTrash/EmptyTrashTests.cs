using Moq;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Application.Features.Trash.EmptyTrash;

namespace noKeyCloud.Application.UnitTests.Features.Trash.EmptyTrash;

public class EmptyTrashTests
{
    private readonly Mock<ITrashRepository> _trashRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly EmptyTrashHandler _handler;

    public EmptyTrashTests()
    {
        _trashRepositoryMock = new Mock<ITrashRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();

        _handler = new EmptyTrashHandler(_trashRepositoryMock.Object, _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task Handle_WhenRepositorySucceeds_ShouldSaveOnceAndReturnSuccess()
    {
        var userId = Guid.NewGuid();

        _trashRepositoryMock
            .Setup(r => r.EmptyTrash(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(TrashOperationOutcome.Ok());

        var result = await _handler.Handle(new EmptyTrashCommand(userId), CancellationToken.None);

        Assert.True(result.IsSuccess);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenRepositoryFails_ShouldReturnFailureAndNotSave()
    {
        _trashRepositoryMock
            .Setup(r => r.EmptyTrash(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(TrashOperationOutcome.Fail("The file content could not be deleted. Try again later."));

        var result = await _handler.Handle(new EmptyTrashCommand(Guid.NewGuid()), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("The file content could not be deleted. Try again later.", result.Error);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
