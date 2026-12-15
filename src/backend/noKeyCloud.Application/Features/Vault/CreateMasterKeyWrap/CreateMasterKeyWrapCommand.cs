using MediatR;
using noKeyCloud.Contracts.Vault;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Vault.CreateMasterKeyWrap;

public record CreateMasterKeyWrapCommand(
    Guid UserId,
    MasterKeyWrapTypeDto Type,
    byte[] EncryptedMasterKey,
    byte[] KeySalt,
    Argon2idParamsDto? Argon2idParams,
    Guid? WebAuthnCredentialId) : IRequest<Result<CreateWrapResponse>>;