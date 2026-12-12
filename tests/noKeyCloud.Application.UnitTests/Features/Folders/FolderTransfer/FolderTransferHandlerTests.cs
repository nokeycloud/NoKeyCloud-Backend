using Moq;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Application.Features.Folders.FolderTransfer;
using noKeyCloud.Domain.Entities;

namespace noKeyCloud.Application.UnitTests.Features.Folders.FolderTransfer;

public class FolderTransferHandlerTests
{
    private readonly Mock<IFolderRepository> _folderRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly FolderTransferHandler _handler;
    private readonly Guid _userId = Guid.NewGuid();

    public FolderTransferHandlerTests()
    {
        _folderRepositoryMock = new Mock<IFolderRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new FolderTransferHandler(_folderRepositoryMock.Object, _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task Handle_WhenFolderIsValid_ShouldTransferFolderAndSaveChanges()
    {
        var destinationId = Guid.NewGuid();
        var folder = CreateFolder(_userId, Guid.NewGuid());
        var command = CreateCommand(_userId, destinationId, [folder.Id]);

        SetupDestinationFolder(CreateFolder(_userId, null, destinationId));
        SetupFolder(folder);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsSuccess);
        _folderRepositoryMock.Verify(x => x.TransferFolder(folder.Id, _userId, destinationId, It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenNoFoldersSelected_ShouldFailWithoutSaving()
    {
        var command = CreateCommand(_userId, Guid.NewGuid(), []);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsSuccess);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenEncryptedKeysAreEmpty_ShouldFailWithoutSaving()
    {
        var folder = CreateFolder(_userId, Guid.NewGuid());
        var command = new FolderTransferCommand(_userId, [folder.Id], [], Guid.NewGuid());

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsSuccess);
        _folderRepositoryMock.Verify(x => x.TransferFolder(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public async Task Handle_WhenEncryptedKeyCountDoesNotMatchFolderCount_ShouldFailWithoutSaving(int keyCount)
    {
        var folderIds = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() };
        var keys = Enumerable.Range(0, keyCount).Select(_ => new byte[] { 1, 2, 3 }).ToList();
        var command = new FolderTransferCommand(_userId, folderIds, keys, Guid.NewGuid());

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsSuccess);
        _folderRepositoryMock.Verify(x => x.TransferFolder(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenMultipleFoldersAreValid_ShouldTransferEachFolderWithItsOwnKey()
    {
        var destinationId = Guid.NewGuid();
        var firstFolder = CreateFolder(_userId, Guid.NewGuid());
        var secondFolder = CreateFolder(_userId, Guid.NewGuid());
        var firstKey = new byte[] { 1, 1, 1 };
        var secondKey = new byte[] { 2, 2, 2 };
        var command = new FolderTransferCommand(_userId, [firstFolder.Id, secondFolder.Id], [firstKey, secondKey], destinationId);

        SetupDestinationFolder(CreateFolder(_userId, null, destinationId));
        SetupFolder(firstFolder);
        SetupFolder(secondFolder);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsSuccess);
        _folderRepositoryMock.Verify(x => x.TransferFolder(firstFolder.Id, _userId, destinationId, It.Is<byte[]>(k => k.SequenceEqual(firstKey)), It.IsAny<CancellationToken>()), Times.Once);
        _folderRepositoryMock.Verify(x => x.TransferFolder(secondFolder.Id, _userId, destinationId, It.Is<byte[]>(k => k.SequenceEqual(secondKey)), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenFolderIsRoot_ShouldFailWithoutSaving()
    {
        var destinationId = Guid.NewGuid();
        var root = CreateFolder(_userId, null);
        var command = CreateCommand(_userId, destinationId, [root.Id]);

        SetupDestinationFolder(CreateFolder(_userId, null, destinationId));
        SetupFolder(root);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsSuccess);
        _folderRepositoryMock.Verify(x => x.TransferFolder(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenFolderBelongsToAnotherUser_ShouldFailWithoutSaving()
    {
        var destinationId = Guid.NewGuid();
        var folder = CreateFolder(Guid.NewGuid(), Guid.NewGuid());
        var command = CreateCommand(_userId, destinationId, [folder.Id]);

        SetupDestinationFolder(CreateFolder(_userId, null, destinationId));
        SetupFolder(folder);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsSuccess);
        _folderRepositoryMock.Verify(x => x.TransferFolder(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenFolderIsAlreadyInDestinationFolder_ShouldFailWithoutSaving()
    {
        var destinationId = Guid.NewGuid();
        var folder = CreateFolder(_userId, destinationId);
        var command = CreateCommand(_userId, destinationId, [folder.Id]);

        SetupDestinationFolder(CreateFolder(_userId, null, destinationId));
        SetupFolder(folder);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsSuccess);
        _folderRepositoryMock.Verify(x => x.TransferFolder(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenDestinationFolderBelongsToAnotherUser_ShouldFailWithoutSaving()
    {
        var destinationId = Guid.NewGuid();
        var folder = CreateFolder(_userId, Guid.NewGuid());
        var command = CreateCommand(_userId, destinationId, [folder.Id]);

        SetupDestinationFolder(CreateFolder(Guid.NewGuid(), null, destinationId));
        SetupFolder(folder);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsSuccess);
        _folderRepositoryMock.Verify(x => x.TransferFolder(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenFolderIsMovedIntoItself_ShouldFailWithoutSaving()
    {
        var folder = CreateFolder(_userId, Guid.NewGuid());
        var command = CreateCommand(_userId, folder.Id, [folder.Id]);

        SetupDestinationFolder(folder);
        SetupFolder(folder);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsSuccess);
        _folderRepositoryMock.Verify(x => x.TransferFolder(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenFolderIsMovedIntoDirectChild_ShouldFailWithoutSaving()
    {
        var folder = CreateFolder(_userId, Guid.NewGuid());
        var child = CreateFolder(_userId, folder.Id);
        var command = CreateCommand(_userId, child.Id, [folder.Id]);

        SetupDestinationFolder(child);
        SetupFolder(folder);
        _folderRepositoryMock
            .Setup(x => x.GetByIdAndUserIdAsync(child.Id, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(child);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsSuccess);
        _folderRepositoryMock.Verify(x => x.TransferFolder(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenFolderIsMovedIntoDeepDescendant_ShouldFailWithoutSaving()
    {
        var folder = CreateFolder(_userId, Guid.NewGuid());
        var middle = CreateFolder(_userId, folder.Id);
        var deep = CreateFolder(_userId, middle.Id);
        var command = CreateCommand(_userId, deep.Id, [folder.Id]);

        SetupDestinationFolder(deep);
        SetupFolder(folder);
        _folderRepositoryMock
            .Setup(x => x.GetByIdAndUserIdAsync(deep.Id, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(deep);
        _folderRepositoryMock
            .Setup(x => x.GetByIdAndUserIdAsync(middle.Id, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(middle);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsSuccess);
        _folderRepositoryMock.Verify(x => x.TransferFolder(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenSecondFolderIsNotFound_ShouldNotSaveAnyChanges()
    {
        var destinationId = Guid.NewGuid();
        var validFolder = CreateFolder(_userId, Guid.NewGuid());
        var missingFolderId = Guid.NewGuid();
        var command = CreateCommand(_userId, destinationId, [validFolder.Id, missingFolderId]);

        SetupDestinationFolder(CreateFolder(_userId, null, destinationId));
        SetupFolder(validFolder);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsSuccess);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenSaveChangesFails_ShouldReturnFailure()
    {
        var destinationId = Guid.NewGuid();
        var folder = CreateFolder(_userId, Guid.NewGuid());
        var command = CreateCommand(_userId, destinationId, [folder.Id]);

        SetupDestinationFolder(CreateFolder(_userId, null, destinationId));
        SetupFolder(folder);
        _unitOfWorkMock
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database is down"));

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("Database is down", result.Error);
    }

    private void SetupDestinationFolder(Folder destinationFolder)
    {
        _folderRepositoryMock
            .Setup(x => x.GetFolderByFolderId(destinationFolder.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(destinationFolder);
    }

    private void SetupFolder(Folder folder)
    {
        _folderRepositoryMock
            .Setup(x => x.GetFolderByFolderId(folder.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(folder);
    }

    private static Folder CreateFolder(Guid userId, Guid? parentFolderId, Guid? id = null)
    {
        return new Folder(id ?? Guid.NewGuid(), Array.Empty<byte>(), Array.Empty<byte>(), DateTime.UtcNow, DateTime.UtcNow, parentFolderId, null, userId);
    }

    private static FolderTransferCommand CreateCommand(Guid userId, Guid destinationFolderId, IReadOnlyList<Guid> folderIds)
    {
        var encryptedKeys = folderIds.Select(_ => new byte[] { 1, 2, 3 }).ToList();
        return new FolderTransferCommand(userId, folderIds, encryptedKeys, destinationFolderId);
    }
}
