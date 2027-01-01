namespace noKeyCloud.Contracts.Vault;

public record GetWrapResponse(
    Guid Id,
    MasterKeyWrapTypeDto Type,
    byte[] EncryptedMasterKey,
    byte[] KeySalt,
    Argon2idParamsDto? Argon2idParams);