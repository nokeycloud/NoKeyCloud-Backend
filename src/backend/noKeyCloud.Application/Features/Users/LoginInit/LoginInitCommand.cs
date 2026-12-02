using MediatR;
using noKeyCloud.Contracts.Authenticate;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Users.LoginInit;

public record LoginInitCommand(
    string Username,
    string Email,
    string StartLoginRequest) : IRequest<Result<LoginInitResponse>>;
