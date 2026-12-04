using MediatR;
using noKeyCloud.Shared.Common;
using noKeyCloud.Contracts.Trash;

namespace noKeyCloud.Application.Features.Trash.ListTrash;

public record ListTrashQuery(Guid UserId) : IRequest<Result<GetTrashResponse>>;

