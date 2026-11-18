using MediatR;
using noKeyCloud.Contracts.Authenticate;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Users.RemoveUser;

public record RemoveUserCommand(
    Guid Id) : IRequest<Result<RemoveUserResponse>>;