using MediatR;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Admin.RevokeRegisterInvite;

public record RevokeRegisterInviteCommand(Guid Id) : IRequest<Result>;