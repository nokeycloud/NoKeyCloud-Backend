using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using noKeyCloud.Contracts.Trash;
using noKeyCloud.Domain.Entities;
using noKeyCloud.Infrastructure;
using noKeyCloud.Infrastructure.Repositories;
using DomainFile = noKeyCloud.Domain.Entities.File;

namespace noKeyCloud.Application.UnitTests.Features.Trash.Repository;

public class TrashRepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DataContext _context;
    private readonly TrashRepository _repository;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Folder _root;
    private readonly Folder _trash;
    private readonly string _storagePath;
    private readonly string? _originalStoragePath;

    public TrashRepositoryTests()
    {
        _originalStoragePath = Environment.GetEnvironmentVariable("BASE_UPLOAD_STORAGE_PATH");
        _storagePath = Path.Combine(Path.GetTempPath(), "nokeycloud-trash-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_storagePath);
        Environment.SetEnvironmentVariable("BASE_UPLOAD_STORAGE_PATH", _storagePath);

        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<DataContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new DataContext(options);
        _context.Database.EnsureCreated();

        var user = new User(_userId, Guid.NewGuid(), "trash-tests@example.com", "trash-tests");
        _root = new Folder(Guid.NewGuid(), [1], [2], DateTime.UtcNow, DateTime.UtcNow, null, _userId);
        _trash = new Folder(Guid.NewGuid(), [1], [2], DateTime.UtcNow, DateTime.UtcNow, _root.Id, _userId, isTrash: true);

        _context.Users.Add(user);
        _context.Folders.AddRange(_root, _trash);
        _context.SaveChanges();

        _repository = new TrashRepository(_context, NullLogger<TrashRepository>.Instance);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
        Environment.SetEnvironmentVariable("BASE_UPLOAD_STORAGE_PATH", _originalStoragePath);

        if (Directory.Exists(_storagePath))
            Directory.Delete(_storagePath, recursive: true);
    }

    private Folder AddFolder(Folder parent)
    {
        var folder = new Folder(
            Guid.NewGuid(), [1], [2], DateTime.UtcNow, DateTime.UtcNow, parent.Id, _userId);

        _context.Folders.Add(folder);
        _context.SaveChanges();
        return folder;
    }

    private DomainFile AddFile(Folder parent, long size = 100)
    {
        var file = new DomainFile(
            Guid.NewGuid(), [9], "text/plain", size, "/", [7], [8], parent.Id, _userId);

        _context.Files.Add(file);
        _context.SaveChanges();

        global::System.IO.File.WriteAllBytes(Path.Combine(_storagePath, $"{file.Id}.nkc"), [1, 2, 3]);
        return file;
    }

    private string ContentPath(DomainFile file) => Path.Combine(_storagePath, $"{file.Id}.nkc");

    private Task<Folder> GetFolderAsync(Guid id) =>
        _context.Folders.AsNoTracking().SingleAsync(f => f.Id == id, TestContext.Current.CancellationToken);

    private Task<DomainFile> GetFileAsync(Guid id) =>
        _context.Files.AsNoTracking().SingleAsync(f => f.Id == id, TestContext.Current.CancellationToken);

    [Fact]
    public async Task MoveToTrash_WithFile_ShouldMoveToTrashFolderAndRememberPreviousFolder()
    {
        var file = AddFile(_root);

        var outcome = await _repository.MoveToTrash(_userId, [file.Id], [], TestContext.Current.CancellationToken);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        Assert.True(outcome.Success);

        var reloaded = await GetFileAsync(file.Id);
        Assert.Equal(_trash.Id, reloaded.ParentFolderId);
        Assert.Equal(_root.Id, reloaded.PreviousFolderId);
        Assert.NotNull(reloaded.TrashedAt);
    }

    [Fact]
    public async Task MoveToTrash_WithFolder_ShouldKeepWholeSubtreeUnderThatFolder()
    {
        var folder = AddFolder(_root);
        var child = AddFolder(folder);
        var fileInside = AddFile(child);

        var outcome = await _repository.MoveToTrash(_userId, [], [folder.Id], TestContext.Current.CancellationToken);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        Assert.True(outcome.Success);

        var reloadedFolder = await GetFolderAsync(folder.Id);
        var reloadedChild = await GetFolderAsync(child.Id);
        var reloadedFile = await GetFileAsync(fileInside.Id);

        Assert.Equal(_trash.Id, reloadedFolder.ParentFolderId);
        Assert.Equal(_root.Id, reloadedFolder.PreviousFolderId);
        Assert.Equal(folder.Id, reloadedChild.ParentFolderId);
        Assert.Null(reloadedChild.PreviousFolderId);
        Assert.Equal(child.Id, reloadedFile.ParentFolderId);
        Assert.Null(reloadedFile.PreviousFolderId);
    }

    [Fact]
    public async Task MoveToTrash_WhenFileIsInsideMovedFolder_ShouldNotDetachFile()
    {
        var folder = AddFolder(_root);
        var fileInside = AddFile(folder);

        var outcome = await _repository.MoveToTrash(_userId, [fileInside.Id], [folder.Id], TestContext.Current.CancellationToken);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        Assert.True(outcome.Success);

        var reloadedFile = await GetFileAsync(fileInside.Id);
        Assert.Equal(folder.Id, reloadedFile.ParentFolderId);
        Assert.Null(reloadedFile.PreviousFolderId);
    }

    [Fact]
    public async Task MoveToTrash_WhenAlreadyInTrash_ShouldSucceed()
    {
        var folder = AddFolder(_root);

        await _repository.MoveToTrash(_userId, [], [folder.Id], TestContext.Current.CancellationToken);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var outcome = await _repository.MoveToTrash(_userId, [], [folder.Id], TestContext.Current.CancellationToken);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        Assert.True(outcome.Success);
        var reloaded = await GetFolderAsync(folder.Id);
        Assert.Equal(_trash.Id, reloaded.ParentFolderId);
    }

    [Fact]
    public async Task MoveToTrash_WithRootFolder_ShouldFail()
    {
        var outcome = await _repository.MoveToTrash(_userId, [], [_root.Id], TestContext.Current.CancellationToken);

        Assert.False(outcome.Success);
        Assert.Contains("root", outcome.Error);
    }

    [Fact]
    public async Task MoveToTrash_WithTrashFolder_ShouldFail()
    {
        var outcome = await _repository.MoveToTrash(_userId, [], [_trash.Id], TestContext.Current.CancellationToken);

        Assert.False(outcome.Success);
        Assert.Contains("trash", outcome.Error);
    }

    [Fact]
    public async Task MoveToTrash_WithUnknownFile_ShouldFail()
    {
        var outcome = await _repository.MoveToTrash(_userId, [Guid.NewGuid()], [], TestContext.Current.CancellationToken);

        Assert.False(outcome.Success);
    }

    [Fact]
    public async Task GetTrashItems_ShouldReturnOnlyTopLevelItems_AndFolderSize()
    {
        var folder = AddFolder(_root);
        AddFile(folder, size: 250);
        var file = AddFile(_root, size: 40);

        await _repository.MoveToTrash(_userId, [file.Id], [folder.Id], TestContext.Current.CancellationToken);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var items = await _repository.GetTrashItems(_userId, TestContext.Current.CancellationToken);

        Assert.Equal(2, items.Count);
        Assert.Contains(items, i => i.Id == file.Id && i.Type == TrashType.File && i.SizeBytes == 40);
        Assert.Contains(items, i => i.Id == folder.Id && i.Type == TrashType.Folder && i.SizeBytes == 250);
    }

    [Fact]
    public async Task Restore_ShouldReturnItemToPreviousFolder()
    {
        var folder = AddFolder(_root);
        var file = AddFile(folder);

        await _repository.MoveToTrash(_userId, [file.Id], [], TestContext.Current.CancellationToken);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var outcome = await _repository.Restore(_userId, [file.Id], [], null, TestContext.Current.CancellationToken);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        Assert.True(outcome.Success);

        var reloaded = await GetFileAsync(file.Id);
        Assert.Equal(folder.Id, reloaded.ParentFolderId);
        Assert.Null(reloaded.PreviousFolderId);
        Assert.Null(reloaded.TrashedAt);
    }

    [Fact]
    public async Task Restore_WhenPreviousFolderNoLongerExists_ShouldRestoreToRoot()
    {
        var folder = AddFolder(_root);
        var file = AddFile(folder);

        await _repository.MoveToTrash(_userId, [file.Id], [], TestContext.Current.CancellationToken);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        _context.Folders.Remove(await _context.Folders.SingleAsync(f => f.Id == folder.Id, TestContext.Current.CancellationToken));
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var trashedItems = await _repository.GetTrashItems(_userId, TestContext.Current.CancellationToken);
        Assert.Contains(trashedItems, i => i.Id == file.Id);

        var outcome = await _repository.Restore(_userId, [file.Id], [], null, TestContext.Current.CancellationToken);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        Assert.True(outcome.Success);

        var reloaded = await GetFileAsync(file.Id);
        Assert.Equal(_root.Id, reloaded.ParentFolderId);
    }

    [Fact]
    public async Task Restore_WhenItemIsNotInTrash_ShouldFail()
    {
        var file = AddFile(_root);

        var outcome = await _repository.Restore(_userId, [file.Id], [], null, TestContext.Current.CancellationToken);

        Assert.False(outcome.Success);
    }

    [Fact]
    public async Task HardDelete_WithFolder_ShouldRemoveSubtreeAndContent()
    {
        var folder = AddFolder(_root);
        var child = AddFolder(folder);
        var file = AddFile(child);

        await _repository.MoveToTrash(_userId, [], [folder.Id], TestContext.Current.CancellationToken);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var outcome = await _repository.HardDelete(_userId, [], [folder.Id], TestContext.Current.CancellationToken);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        Assert.True(outcome.Success);
        Assert.False(await _context.Folders.AsNoTracking().AnyAsync(f => f.Id == folder.Id || f.Id == child.Id, TestContext.Current.CancellationToken));
        Assert.False(await _context.Files.AsNoTracking().AnyAsync(f => f.Id == file.Id, TestContext.Current.CancellationToken));
        Assert.False(global::System.IO.File.Exists(ContentPath(file)));
    }

    [Fact]
    public async Task EmptyTrash_ShouldRemoveAllTrashedItems()
    {
        var folder = AddFolder(_root);
        AddFile(folder);
        var file = AddFile(_root);

        await _repository.MoveToTrash(_userId, [file.Id], [folder.Id], TestContext.Current.CancellationToken);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var outcome = await _repository.EmptyTrash(_userId, TestContext.Current.CancellationToken);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        Assert.True(outcome.Success);

        var items = await _repository.GetTrashItems(_userId, TestContext.Current.CancellationToken);
        Assert.Empty(items);
        Assert.Empty(await _context.Files.AsNoTracking().Where(f => f.ParentFolderId == _trash.Id).ToListAsync(TestContext.Current.CancellationToken));
    }
}






