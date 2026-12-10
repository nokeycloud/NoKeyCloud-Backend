namespace noKeyCloud.Contracts.Vault;

public record CreateWrapRequest(
    MasterKeyWrapTypeDto Type,
    byte[] EncryptedMasterKey,
    byte[] KeySalt,
    Argon2idParamsDto? Argon2idParams = null,
    Guid? WebAuthnCredentialId = null);