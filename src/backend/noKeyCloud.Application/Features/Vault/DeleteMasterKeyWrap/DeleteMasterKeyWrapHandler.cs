using MediatR;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Vault.DeleteMasterKeyWrap;

public class DeleteMasterKeyWrapHandler(
    IMasterKeyWrapRepository masterKeyWrapRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteMasterKeyWrapCommand, Result>
{
    public async Task<Result> Handle(
        DeleteMasterKeyWrapCommand request,
        CancellationToken cancellationToken)
    {
        var allWraps = await masterKeyWrapRepository.GetAllByUserIdAsync(request.UserId, cancellationToken);
        if (allWraps.Count <= 1)
        {
            return Result.Failure("Cannot delete the last remaining master key wrap.");
        }

        var wrap = await masterKeyWrapRepository.GetByIdAndUserIdAsync(
            request.WrapId,
            request.UserId,
            cancellationToken);

        if (wrap is null)
        {
            return Result.Failure("Master key wrap not found.");
        }

        masterKeyWrapRepository.Delete(wrap);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}