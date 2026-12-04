using Microsoft.EntityFrameworkCore;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Domain.Entities;

namespace noKeyCloud.Infrastructure.Repositories;

public class FolderRepository : IFolderRepository
{
    private readonly DataContext _context;

    public FolderRepository(DataContext context)
    {
        _context = context;
    }

    public async Task<Folder?> GetFolderByFolderId(Guid folderId, CancellationToken cancellationToken)
    {
        return await _context.Folders.FirstOrDefaultAsync(u => u.Id == folderId, cancellationToken);
    }

    public async Task<(List<Domain.Entities.File>, List<Folder>)> GetFilesOrContentAsync(Guid folderId, Guid userId, CancellationToken cancellationToken)
    {
        var folder = await _context.Folders
            .Include(f => f.Files)
            .Include(f => f.SubFolders)
            .FirstOrDefaultAsync(f => f.Id == folderId && f.UserId == userId, cancellationToken);

        if (folder == null)
        {
            throw new Exception("Folder not found");
        }

        return (folder.Files.ToList(), folder.SubFolders.Where(f => !f.IsTrash).ToList());
    }

    public void Add(Folder folder)
    {
        _context.Folders.Add(folder);
    }

    public async Task<Folder> GetUserHomeFolder(Guid UserId, CancellationToken cancellationToken)
    {
        var folder = await _context.Folders
            .FirstOrDefaultAsync(f => f.UserId == UserId && f.ParentFolderId == null, cancellationToken);
        return folder;
    }

    public async Task<Folder?> GetByIdAndUserIdAsync(Guid folderId, Guid userId, CancellationToken cancellationToken)
    {
        return await _context.Folders
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == folderId && x.UserId == userId, cancellationToken);
    }

    public async Task<bool> IsInTrashAsync(Guid folderId, Guid userId, CancellationToken cancellationToken)
    {
        var folders = await _context.Folders
            .Where(f => f.UserId == userId)
            .ToListAsync(cancellationToken);

        var byId = folders.ToDictionary(f => f.Id);

        if (!byId.TryGetValue(folderId, out var folder))
            return false;

        var visited = new HashSet<Guid>();
        Folder? current = folder;

        while (current is not null && visited.Add(current.Id))
        {
            if (current.IsTrash || current.IsInTrash)
                return true;

            current = current.ParentFolderId is Guid parentId && byId.TryGetValue(parentId, out var parent)
                ? parent
                : null;
        }

        return false;
    }
}
