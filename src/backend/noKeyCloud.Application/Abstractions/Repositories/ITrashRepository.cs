using noKeyCloud.Contracts.Trash;

namespace noKeyCloud.Application.Abstractions.Repositories;

public interface ITrashRepository
{
    Task<IReadOnlyList<TrashItem>> GetTrashItems(Guid userId, CancellationToken cancellationToken);

    Task<TrashOperationOutcome> MoveToTrash(
        Guid userId,
        IReadOnlyList<Guid> fileIds,
        IReadOnlyList<Guid> folderIds,
        CancellationToken cancellationToken);

    Task<TrashOperationOutcome> Restore(
        Guid userId,
        IReadOnlyList<Guid> fileIds,
        IReadOnlyList<Guid> folderIds,
        Guid? targetFolderId,
        CancellationToken cancellationToken);

    Task<TrashOperationOutcome> HardDelete(
        Guid userId,
        IReadOnlyList<Guid> fileIds,
        IReadOnlyList<Guid> folderIds,
        CancellationToken cancellationToken);

    Task<TrashOperationOutcome> EmptyTrash(Guid userId, CancellationToken cancellationToken);
}
