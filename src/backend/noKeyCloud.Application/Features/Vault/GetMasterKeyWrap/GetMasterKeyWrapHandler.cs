using MediatR;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Contracts.Vault;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Vault.GetMasterKeyWrap;

public class GetMasterKeyWrapHandler(IMasterKeyWrapRepository masterKeyWrapRepository)
    : IRequestHandler<GetMasterKeyWrapQuery, Result<GetWrapResponse>>
{
    public async Task<Result<GetWrapResponse>> Handle(
        GetMasterKeyWrapQuery request,
        CancellationToken cancellationToken)
    {
        var wrapType = VaultWrapMapper.ToDomain(request.TypeDto);
        var wrap = await masterKeyWrapRepository.GetByUserIdAndTypeAsync(
            request.UserId,
            wrapType,
            cancellationToken);

        if (wrap is null)
        {
            return Result<GetWrapResponse>.Failure("Master key wrap not found.");
        }

        return Result<GetWrapResponse>.Success(VaultWrapMapper.ToResponse(wrap));
    }
}