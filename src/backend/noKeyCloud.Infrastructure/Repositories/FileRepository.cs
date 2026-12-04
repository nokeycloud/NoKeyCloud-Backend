using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using noKeyCloud.Application.Abstractions.Repositories;
using File = noKeyCloud.Domain.Entities.File;

namespace noKeyCloud.Infrastructure.Repositories;

public class FileRepository : IFileRepository
{
    private const string FileExtension = ".nkc";
    private readonly DataContext _context;
    private readonly ILogger<FileRepository> _logger;
    private readonly string _baseStoragePath;

    public FileRepository(DataContext context, ILogger<FileRepository> logger)
    {
        _context = context;
        _logger = logger;

        var envPath = Environment.GetEnvironmentVariable("BASE_UPLOAD_STORAGE_PATH");
        if (string.IsNullOrWhiteSpace(envPath))
        {
            throw new InvalidOperationException("Required environment variable 'BASE_UPLOAD_STORAGE_PATH' is missing or empty. Configure 'BASE_UPLOAD_STORAGE_PATH' before starting the application.");
        }
        _baseStoragePath = envPath;

        if (!Directory.Exists(_baseStoragePath))
        {
            Directory.CreateDirectory(_baseStoragePath);
        }
    }

    private string GetFullPath(File file)
    {
        return Path.Combine(_baseStoragePath, $"{file.Id}{FileExtension}");
    }

    public async Task CreateFile(File file, CancellationToken cancellationToken, byte[]? fileContent = null)
    {
        var fullPath = GetFullPath(file);

        var exists = await _context.Files.AnyAsync(f => f.Id == file.Id, cancellationToken);

        try
        {
            if (exists)
            {
                if (fileContent != null || !System.IO.File.Exists(fullPath))
                {
                    await System.IO.File.WriteAllBytesAsync(fullPath, fileContent ?? Array.Empty<byte>(), cancellationToken);
                }
            }
            else
            {
                await System.IO.File.WriteAllBytesAsync(fullPath, fileContent ?? Array.Empty<byte>(), cancellationToken);

                await _context.Files.AddAsync(file, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            throw new Exception("Couldn't upload content.", ex);
        }
    }

    public async Task<(File, byte[])> GetFileById(Guid fileId, Guid userId, CancellationToken cancellationToken)
    {
        var file = await _context.Files.FirstOrDefaultAsync(f => f.Id == fileId, cancellationToken);
        if (file == null)
        {
            throw new Exception("Didnt find the file");
        }
        if (file.UserId != userId)
        {
            throw new Exception("Unauthorized access to the file.");
        }
        if (await IsFileInTrashAsync(file, userId, cancellationToken))
        {
            throw new Exception("File is in the trash.");
        }

        var fullPath = GetFullPath(file);
        await DoesFileEvenExists(file, fullPath, cancellationToken);

        var fileContent = await DownloadFile(file, fullPath, cancellationToken);
        return (file, fileContent);
    }

    public async Task<byte[]> DownloadFile(File file, string fullPath, CancellationToken cancellationToken)
    {
        if (!System.IO.File.Exists(fullPath))
        {
            throw new Exception("Couldn't find the file content.");
        }
        var fileContent = await System.IO.File.ReadAllBytesAsync(fullPath, cancellationToken);
        return fileContent;
    }

    public async Task<File> DoesFileEvenExists(File file, string fullPath, CancellationToken cancellationToken)
    {
        if (System.IO.File.Exists(fullPath))
        {
            return file;
        }

        _context.Files.Remove(file);
        await _context.SaveChangesAsync(cancellationToken);

        throw new Exception("Couldn't find the file content, so the record was removed.");
    }

    private async Task<bool> IsFileInTrashAsync(File file, Guid userId, CancellationToken cancellationToken)
    {
        if (file.IsInTrash)
            return true;

        var folders = await _context.Folders
            .Where(f => f.UserId == userId)
            .ToListAsync(cancellationToken);

        var byId = folders.ToDictionary(f => f.Id);
        var visited = new HashSet<Guid>();
        Guid? current = file.ParentFolderId;

        while (current is Guid id && visited.Add(id))
        {
            if (!byId.TryGetValue(id, out var folder))
                break;

            if (folder.IsTrash || folder.IsInTrash)
                return true;

            current = folder.ParentFolderId;
        }

        return false;
    }
}
