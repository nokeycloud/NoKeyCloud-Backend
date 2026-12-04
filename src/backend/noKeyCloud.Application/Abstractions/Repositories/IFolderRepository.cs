using noKeyCloud.Domain.Entities;

namespace noKeyCloud.Application.Abstractions.Repositories;

public interface IFolderRepository
{
    Task<Folder?> GetFolderByFolderId(Guid folderId, CancellationToken cancellationToken);

    Task<(List<noKeyCloud.Domain.Entities.File>, List<Folder>)> GetFilesOrContentAsync(Guid folderId, Guid userId, CancellationToken cancellationToken);

    void Add(Folder folder);

    Task<Folder> GetUserHomeFolder(Guid userId, CancellationToken cancellationToken);

    Task<Folder?> GetByIdAndUserIdAsync(Guid folderId, Guid userId, CancellationToken cancellationToken);

    Task<bool> IsInTrashAsync(Guid folderId, Guid userId, CancellationToken cancellationToken);
}
