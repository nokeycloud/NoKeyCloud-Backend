using Moq;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Application.Features.Files.FileTransfer;
using noKeyCloud.Domain.Entities;

namespace noKeyCloud.Application.UnitTests.Features.File.FileTransfer;

public class FileTransferHandlerTests
{
    private readonly Mock<IFolderRepository> _folderRepositoryMock;
    private readonly Mock<IFileRepository> _fileRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly FileTransferHandler _handler;
    private readonly Guid _userId = Guid.NewGuid();

    public FileTransferHandlerTests()
    {
        _folderRepositoryMock = new Mock<IFolderRepository>();
        _fileRepositoryMock = new Mock<IFileRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new FileTransferHandler(_folderRepositoryMock.Object, _fileRepositoryMock.Object, _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task Handle_WhenFileIsValid_ShouldTransferFileAndSaveChanges()
    {
        var destinationId = Guid.NewGuid();
        var file = CreateFile(_userId, Guid.NewGuid());
        var command = CreateCommand(_userId, destinationId, [file.Id]);

        SetupDestinationFolder(CreateFolder(_userId, null, destinationId));
        SetupFile(file);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsSuccess);
        _fileRepositoryMock.Verify(x => x.TransferFile(file.Id, _userId, destinationId, It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenNoFilesSelected_ShouldFailWithoutSaving()
    {
        var command = CreateCommand(_userId, Guid.NewGuid(), []);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsSuccess);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenEncryptedKeysAreEmpty_ShouldFailWithoutSaving()
    {
        var file = CreateFile(_userId, Guid.NewGuid());
        var command = new FileTransferCommand(_userId, [file.Id], [], Guid.NewGuid());

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsSuccess);
        _fileRepositoryMock.Verify(x => x.TransferFile(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public async Task Handle_WhenEncryptedKeyCountDoesNotMatchFileCount_ShouldFailWithoutSaving(int keyCount)
    {
        var fileIds = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() };
        var keys = Enumerable.Range(0, keyCount).Select(_ => new byte[] { 1, 2, 3 }).ToList();
        var command = new FileTransferCommand(_userId, fileIds, keys, Guid.NewGuid());

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsSuccess);
        _fileRepositoryMock.Verify(x => x.TransferFile(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenMultipleFilesAreValid_ShouldTransferEachFileWithItsOwnKey()
    {
        var destinationId = Guid.NewGuid();
        var firstFile = CreateFile(_userId, Guid.NewGuid());
        var secondFile = CreateFile(_userId, Guid.NewGuid());
        var firstKey = new byte[] { 1, 1, 1 };
        var secondKey = new byte[] { 2, 2, 2 };
        var command = new FileTransferCommand(_userId, [firstFile.Id, secondFile.Id], [firstKey, secondKey], destinationId);

        SetupDestinationFolder(CreateFolder(_userId, null, destinationId));
        SetupFile(firstFile);
        SetupFile(secondFile);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsSuccess);
        _fileRepositoryMock.Verify(x => x.TransferFile(firstFile.Id, _userId, destinationId, It.Is<byte[]>(k => k.SequenceEqual(firstKey)), It.IsAny<CancellationToken>()), Times.Once);
        _fileRepositoryMock.Verify(x => x.TransferFile(secondFile.Id, _userId, destinationId, It.Is<byte[]>(k => k.SequenceEqual(secondKey)), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenFileBelongsToAnotherUser_ShouldFailWithoutSaving()
    {
        var destinationId = Guid.NewGuid();
        var file = CreateFile(Guid.NewGuid(), Guid.NewGuid());
        var command = CreateCommand(_userId, destinationId, [file.Id]);

        SetupDestinationFolder(CreateFolder(_userId, null, destinationId));
        SetupFile(file);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsSuccess);
        _fileRepositoryMock.Verify(x => x.TransferFile(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenFileIsAlreadyInDestinationFolder_ShouldFailWithoutSaving()
    {
        var destinationId = Guid.NewGuid();
        var file = CreateFile(_userId, destinationId);
        var command = CreateCommand(_userId, destinationId, [file.Id]);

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
        var command = CreateCommand(_userId, destinationId, [file.Id]);

        SetupDestinationFolder(CreateFolder(Guid.NewGuid(), null, destinationId));
        SetupFile(file);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsSuccess);
        _fileRepositoryMock.Verify(x => x.TransferFile(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenSecondFileIsNotFound_ShouldNotSaveAnyChanges()
    {
        var destinationId = Guid.NewGuid();
        var validFile = CreateFile(_userId, Guid.NewGuid());
        var missingFileId = Guid.NewGuid();
        var command = CreateCommand(_userId, destinationId, [validFile.Id, missingFileId]);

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
        var command = CreateCommand(_userId, destinationId, [file.Id]);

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

    private static FileTransferCommand CreateCommand(Guid userId, Guid destinationFolderId, IReadOnlyList<Guid> fileIds)
    {
        var encryptedKeys = fileIds.Select(_ => new byte[] { 1, 2, 3 }).ToList();
        return new FileTransferCommand(userId, fileIds, encryptedKeys, destinationFolderId);
    }
}
