using Moq;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Application.Features.Folders.TransferFileOrFolder;
using noKeyCloud.Domain.Entities;

namespace noKeyCloud.Application.UnitTests.Features.Folders.TransferFileOrFolder;

public class TransferFileOrFolderHandlerTests
{
    private readonly Mock<IFolderRepository> _folderRepositoryMock;
    private readonly Mock<IFileRepository> _fileRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly TransferFileOrFolderHandler _handler;
    private readonly Guid _userId = Guid.NewGuid();

    public TransferFileOrFolderHandlerTests()
    {
        _folderRepositoryMock = new Mock<IFolderRepository>();
        _fileRepositoryMock = new Mock<IFileRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new TransferFileOrFolderHandler(_folderRepositoryMock.Object, _fileRepositoryMock.Object, _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task Handle_WhenFileIsValid_ShouldTransferFileAndSaveChanges()
    {
        var destinationId = Guid.NewGuid();
        var file = CreateFile(_userId, Guid.NewGuid());
        var command = CreateCommand(_userId, destinationId, fileIds: [file.Id]);

        SetupDestinationFolder(CreateFolder(_userId, null, destinationId));
        SetupFile(file);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsSuccess);
        _fileRepositoryMock.Verify(x => x.TransferFile(file.Id, _userId, destinationId, It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenFileBelongsToAnotherUser_ShouldFailWithoutSaving()
    {
        var destinationId = Guid.NewGuid();
        var file = CreateFile(Guid.NewGuid(), Guid.NewGuid());
        var command = CreateCommand(_userId, destinationId, fileIds: [file.Id]);

        SetupDestinationFolder(CreateFolder(_userId, null, destinationId));
        SetupFile(file);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsSuccess);
        _fileRepositoryMock.Verify(x => x.TransferFile(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenFileIsAlreadyInDestinationFolder_ShouldFail()
    {
        var destinationId = Guid.NewGuid();
        var file = CreateFile(_userId, destinationId);
        var command = CreateCommand(_userId, destinationId, fileIds: [file.Id]);

        SetupDestinationFolder(CreateFolder(_userId, null, destinationId));
        SetupFile(file);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsSuccess);
        _fileRepositoryMock.Verify(x => x.TransferFile(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenDestinationFolderBelongsToAnotherUser_ShouldFailWithoutSaving()
    {
        var destinationId = Guid.NewGuid();
        var file = CreateFile(_userId, Guid.NewGuid());
        var command = CreateCommand(_userId, destinationId, fileIds: [file.Id]);

        SetupDestinationFolder(CreateFolder(Guid.NewGuid(), null, destinationId));
        SetupFile(file);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsSuccess);
        _fileRepositoryMock.Verify(x => x.TransferFile(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenFolderIsValid_ShouldTransferFolderAndSaveChanges()
    {
        var destinationId = Guid.NewGuid();
        var folder = CreateFolder(_userId, Guid.NewGuid());
        var command = CreateCommand(_userId, destinationId, folderIds: [folder.Id]);

        SetupDestinationFolder(CreateFolder(_userId, null, destinationId));
        SetupFolder(folder);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsSuccess);
        _folderRepositoryMock.Verify(x => x.TransferFolder(folder.Id, _userId, destinationId, It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenFolderIsMovedIntoItself_ShouldFailWithoutSaving()
    {
        var folder = CreateFolder(_userId, Guid.NewGuid());
        var command = CreateCommand(_userId, folder.Id, folderIds: [folder.Id]);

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
        var command = CreateCommand(_userId, child.Id, folderIds: [folder.Id]);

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
        var command = CreateCommand(_userId, deep.Id, folderIds: [folder.Id]);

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
    public async Task Handle_WhenSecondFileIsNotFound_ShouldNotSaveAnyChanges()
    {
        var destinationId = Guid.NewGuid();
        var validFile = CreateFile(_userId, Guid.NewGuid());
        var missingFileId = Guid.NewGuid();
        var command = CreateCommand(_userId, destinationId, fileIds: [validFile.Id, missingFileId]);

        SetupDestinationFolder(CreateFolder(_userId, null, destinationId));
        SetupFile(validFile);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsSuccess);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenSaveChangesFails_ShouldReturnFailure()
    {
        var destinationId = Guid.NewGuid();
        var file = CreateFile(_userId, Guid.NewGuid());
        var command = CreateCommand(_userId, destinationId, fileIds: [file.Id]);

        SetupDestinationFolder(CreateFolder(_userId, null, destinationId));
        SetupFile(file);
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

    private void SetupFile(noKeyCloud.Domain.Entities.File file)
    {
        _fileRepositoryMock
            .Setup(x => x.GetFileById(file.Id, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((file, Array.Empty<byte>()));
    }

    private static Folder CreateFolder(Guid userId, Guid? parentFolderId, Guid? id = null)
    {
        return new Folder(id ?? Guid.NewGuid(), Array.Empty<byte>(), Array.Empty<byte>(), DateTime.UtcNow, DateTime.UtcNow, parentFolderId, null, userId);
    }

    private static noKeyCloud.Domain.Entities.File CreateFile(Guid userId, Guid parentFolderId)
    {
        return new noKeyCloud.Domain.Entities.File(Guid.NewGuid(), Array.Empty<byte>(), "text/plain", 0, "path", Array.Empty<byte>(), Array.Empty<byte>(), parentFolderId, userId, null);
    }

    private static TransferFileOrFolderCommand CreateCommand(Guid userId, Guid destinationFolderId, IReadOnlyList<Guid>? fileIds = null, IReadOnlyList<Guid>? folderIds = null)
    {
        return new TransferFileOrFolderCommand(
            userId,
            fileIds ?? Array.Empty<Guid>(),
            new byte[] { 1, 2, 3 },
            folderIds ?? Array.Empty<Guid>(),
            destinationFolderId);
    }
}
