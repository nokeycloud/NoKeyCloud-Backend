using MediatR;
using noKeyCloud.Contracts.Folders;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Folders.SoftDeleteFolder;

public record SoftDeleteFolderCommand(
    Guid userId,
    Guid folderId

) : IRequest<Result<SoftDeleteFolderResponse>>;