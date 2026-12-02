using MediatR;
using noKeyCloud.Contracts.Folders;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Folders.ListContent;

public record ListContentQuery(
    Guid FolderId,
    Guid UserId
    ) : IRequest<Result<ListContentResponse>>;



