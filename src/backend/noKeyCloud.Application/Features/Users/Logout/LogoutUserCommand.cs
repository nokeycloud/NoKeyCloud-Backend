using MediatR;
using noKeyCloud.Contracts.Authenticate;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Users.Logout;

public record LogoutUserCommand(
    Guid UserId,
    string RefreshToken) : IRequest<Result<LogoutUserResponse>>;