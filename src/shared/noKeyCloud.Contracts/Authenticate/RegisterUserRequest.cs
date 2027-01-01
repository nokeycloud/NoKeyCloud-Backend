using noKeyCloud.Contracts.Vault;

namespace noKeyCloud.Contracts.Authenticate;

public class RegisterUserRequest
{
    public Guid UserIdentifier { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public required string RegistrationRecord { get; set; }
    public required byte[] EncryptedMasterKey { get; set; }
    public required byte[] KeySalt { get; set; }
    public required byte[] RecoveryEncryptedMasterKey { get; set; }
    public required byte[] RootFolderKey { get; set; }
    public required byte[] TrashFolderKey { get; set; }
    public string? RegisterInviteCode { get; set; }
    public required Argon2idParamsDto Argon2idParams { get; set; }
    public required byte[] RecoverySalt { get; set; }
    public required Argon2idParamsDto RecoveryArgon2idParams { get; set; }
}