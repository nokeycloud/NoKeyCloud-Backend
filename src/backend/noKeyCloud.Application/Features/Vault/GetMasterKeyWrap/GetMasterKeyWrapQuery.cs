using MediatR;
using noKeyCloud.Contracts.Vault;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Vault.GetMasterKeyWrap;

public record GetMasterKeyWrapQuery(Guid UserId, MasterKeyWrapTypeDto TypeDto) : IRequest<Result<GetWrapResponse>>;