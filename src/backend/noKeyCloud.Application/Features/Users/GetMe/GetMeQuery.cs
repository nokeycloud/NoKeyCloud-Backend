using MediatR;
using noKeyCloud.Contracts.User;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Users.GetMe;

public record GetMeQuery(Guid UserId) : IRequest<Result<GetMeResponse>>;