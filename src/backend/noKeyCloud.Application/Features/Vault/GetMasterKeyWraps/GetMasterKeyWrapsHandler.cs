using MediatR;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Contracts.Vault;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Vault.GetMasterKeyWraps;

public class GetMasterKeyWrapsHandler(IMasterKeyWrapRepository masterKeyWrapRepository)
    : IRequestHandler<GetMasterKeyWrapsQuery, Result<GetWrapsResponse>>
{
    public async Task<Result<GetWrapsResponse>> Handle(
        GetMasterKeyWrapsQuery request,
        CancellationToken cancellationToken)
    {
        var wraps = await masterKeyWrapRepository.GetAllByUserIdAsync(request.UserId, cancellationToken);
        var response = wraps.Select(VaultWrapMapper.ToResponse).ToList();

        return Result<GetWrapsResponse>.Success(new GetWrapsResponse(response));
    }
}