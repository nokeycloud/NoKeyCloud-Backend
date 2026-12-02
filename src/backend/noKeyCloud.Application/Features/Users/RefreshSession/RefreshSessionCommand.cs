using MediatR;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Users.RefreshSession;

public record RefreshSessionCommand(
    string RefreshToken) : IRequest<Result<RefreshSessionResult>>;