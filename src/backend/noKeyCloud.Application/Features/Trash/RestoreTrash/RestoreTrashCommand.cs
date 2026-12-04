using MediatR;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Trash.RestoreTrash;

public record RestoreTrashCommand(
    Guid UserId,
    IReadOnlyList<Guid> FileIds,
    IReadOnlyList<Guid> FolderIds,
    Guid? TargetFolderId
) : IRequest<Result>;

