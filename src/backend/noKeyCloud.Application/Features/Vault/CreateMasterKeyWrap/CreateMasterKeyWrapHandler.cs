using MediatR;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Contracts.Vault;
using noKeyCloud.Domain.Entities;
using noKeyCloud.Domain.Enums;
using noKeyCloud.Domain.ValueObjects;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Vault.CreateMasterKeyWrap;

public class CreateMasterKeyWrapHandler(
    IMasterKeyWrapRepository masterKeyWrapRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateMasterKeyWrapCommand, Result<CreateWrapResponse>>
{
    public async Task<Result<CreateWrapResponse>> Handle(
        CreateMasterKeyWrapCommand request,
        CancellationToken cancellationToken)
    {
        if (request.EncryptedMasterKey.Length == 0 || request.KeySalt.Length != Argon2idParams.SaltLength)
        {
            return Result<CreateWrapResponse>.Failure("Invalid master key wrap parameters.");
        }

        var wrapType = VaultWrapMapper.ToDomain(request.Type);

        if (wrapType == MasterKeyWrapType.OpaquePassword)
        {
            var existing = await masterKeyWrapRepository.GetByUserIdAndTypeAsync(
                request.UserId,
                MasterKeyWrapType.OpaquePassword,
                cancellationToken);

            if (existing is not null)
            {
                return Result<CreateWrapResponse>.Failure("An OpaquePassword wrap already exists for this user.");
            }
        }

        try
        {
            var kdfParams = request.Argon2idParams is null
                ? null
                : new Argon2idParams(
                    request.Argon2idParams.MemorySizeKiB,
                    request.Argon2idParams.Iterations,
                    request.Argon2idParams.Parallelism);

            var wrap = new MasterKeyWrap(
                Guid.NewGuid(),
                request.UserId,
                wrapType,
                request.EncryptedMasterKey,
                request.KeySalt,
                kdfParams,
                request.WebAuthnCredentialId);

            masterKeyWrapRepository.Add(wrap);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<CreateWrapResponse>.Success(new CreateWrapResponse(wrap.Id));
        }
        catch (ArgumentException)
        {
            return Result<CreateWrapResponse>.Failure("Invalid master key wrap parameters.");
        }
    }
}