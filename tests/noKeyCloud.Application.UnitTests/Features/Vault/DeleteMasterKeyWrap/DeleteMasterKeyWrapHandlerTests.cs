using Moq;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Application.Features.Vault.DeleteMasterKeyWrap;
using noKeyCloud.Domain.Entities;
using noKeyCloud.Domain.Enums;
using noKeyCloud.Domain.ValueObjects;

namespace noKeyCloud.Application.UnitTests.Features.Vault.DeleteMasterKeyWrap;

public class DeleteMasterKeyWrapHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly Mock<IMasterKeyWrapRepository> _repositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly DeleteMasterKeyWrapHandler _handler;

    public DeleteMasterKeyWrapHandlerTests()
    {
        _repositoryMock = new Mock<IMasterKeyWrapRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new DeleteMasterKeyWrapHandler(_repositoryMock.Object, _unitOfWorkMock.Object);
    }

    private static MasterKeyWrap CreateWrap(Guid userId, MasterKeyWrapType type = MasterKeyWrapType.Passphrase) =>
        new(
            Guid.NewGuid(),
            userId,
            type,
            [1, 2, 3],
            Enumerable.Repeat((byte)4, Argon2idParams.SaltLength).ToArray(),
            Argon2idParams.Default);

    [Fact]
    public async Task Handle_WhenMultipleWrapsExistAndTargetFound_ShouldDeleteAndSave()
    {
        var userId = Guid.NewGuid();
        var wrap1 = CreateWrap(userId, MasterKeyWrapType.OpaquePassword);
        var wrap2 = CreateWrap(userId, MasterKeyWrapType.Passphrase);

        _repositoryMock
            .Setup(r => r.GetAllByUserIdAsync(userId, Ct))
            .ReturnsAsync([wrap1, wrap2]);
        _repositoryMock
            .Setup(r => r.GetByIdAndUserIdAsync(wrap2.Id, userId, Ct))
            .ReturnsAsync(wrap2);

        var result = await _handler.Handle(new DeleteMasterKeyWrapCommand(userId, wrap2.Id), Ct);

        Assert.True(result.IsSuccess);
        _repositoryMock.Verify(r => r.Delete(wrap2), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(Ct), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenOnlyOneWrapExists_ShouldReturnFailureAndNotDelete()
    {
        var userId = Guid.NewGuid();
        var onlyWrap = CreateWrap(userId, MasterKeyWrapType.OpaquePassword);

        _repositoryMock
            .Setup(r => r.GetAllByUserIdAsync(userId, Ct))
            .ReturnsAsync([onlyWrap]);

        var result = await _handler.Handle(new DeleteMasterKeyWrapCommand(userId, onlyWrap.Id), Ct);

        Assert.False(result.IsSuccess);
        Assert.Equal("Cannot delete the last remaining master key wrap.", result.Error);
        _repositoryMock.Verify(r => r.Delete(It.IsAny<MasterKeyWrap>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenUserHasNoWraps_ShouldReturnFailureAndNotDelete()
    {
        var userId = Guid.NewGuid();
        _repositoryMock
            .Setup(r => r.GetAllByUserIdAsync(userId, Ct))
            .ReturnsAsync([]);

        var result = await _handler.Handle(new DeleteMasterKeyWrapCommand(userId, Guid.NewGuid()), Ct);

        Assert.False(result.IsSuccess);
        Assert.Equal("Cannot delete the last remaining master key wrap.", result.Error);
        _repositoryMock.Verify(r => r.Delete(It.IsAny<MasterKeyWrap>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenTargetWrapNotFound_ShouldReturnFailureAndNotDelete()
    {
        var userId = Guid.NewGuid();
        var missingWrapId = Guid.NewGuid();
        var wrap1 = CreateWrap(userId, MasterKeyWrapType.OpaquePassword);
        var wrap2 = CreateWrap(userId, MasterKeyWrapType.Passphrase);

        _repositoryMock
            .Setup(r => r.GetAllByUserIdAsync(userId, Ct))
            .ReturnsAsync([wrap1, wrap2]);
        _repositoryMock
            .Setup(r => r.GetByIdAndUserIdAsync(missingWrapId, userId, Ct))
            .ReturnsAsync((MasterKeyWrap?)null);

        var result = await _handler.Handle(new DeleteMasterKeyWrapCommand(userId, missingWrapId), Ct);

        Assert.False(result.IsSuccess);
        Assert.Equal("Master key wrap not found.", result.Error);
        _repositoryMock.Verify(r => r.Delete(It.IsAny<MasterKeyWrap>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}