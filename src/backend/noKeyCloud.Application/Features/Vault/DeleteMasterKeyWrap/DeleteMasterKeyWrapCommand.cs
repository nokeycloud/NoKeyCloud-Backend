using MediatR;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Vault.DeleteMasterKeyWrap;

public record DeleteMasterKeyWrapCommand(Guid UserId, Guid WrapId) : IRequest<Result>;