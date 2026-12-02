using MediatR;
using noKeyCloud.Contracts.Folders;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Folders.GetAncestry;

public record GetAncestryQuery(
    Guid UserId,
    Guid FolderId) : IRequest<Result<GetAncestryResponse>>;
