using MediatR;
using noKeyCloud.Contracts.Vault;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Vault.GetMasterKeyWraps;

public record GetMasterKeyWrapsQuery(Guid UserId) : IRequest<Result<GetWrapsResponse>>;