using MediatR;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Trash.EmptyTrash;

public record EmptyTrashCommand(Guid UserId) : IRequest<Result>;

