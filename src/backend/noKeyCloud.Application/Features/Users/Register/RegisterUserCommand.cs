using MediatR;
using noKeyCloud.Contracts.Vault;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Users.Register;

public record RegisterUserCommand(
    Guid UserIdentifier,
    string Username,
    string Email,
    string RegistrationRecord,
    byte[] EncryptedMasterKey,
    byte[] KeySalt,
    byte[] RecoveryEncryptedMasterKey,
    byte[] RootFolderKey,
    byte[] TrashFolderKey,
    string? RegisterInviteCode,
    Argon2idParamsDto Argon2idParams,
    byte[] RecoverySalt,
    Argon2idParamsDto RecoveryArgon2idParams) : IRequest<Result>;