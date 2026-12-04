using MediatR;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Trash.TrashItems;

public record TrashItemsCommand(
    IReadOnlyList<Guid> FileIds,
    IReadOnlyList<Guid> FolderIds,
    Guid UserId
) : IRequest<Result>;

