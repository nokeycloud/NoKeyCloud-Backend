using MediatR;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Trash.HardDeleteItems;

public record HardDeleteItemsCommand(
    Guid UserId,
    IReadOnlyList<Guid> FileIds,
    IReadOnlyList<Guid> FolderIds
) : IRequest<Result>;

