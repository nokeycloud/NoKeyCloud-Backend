using noKeyCloud.Domain.Enums;
using noKeyCloud.Domain.ValueObjects;

namespace noKeyCloud.Domain.Entities;

public class RecoveryMethod
{
    public Guid Id { get; private set; }
    public RecoveryMethodType RecoveryMethodType { get; private set; }
    public byte[] EncryptedRecoveryData { get; private set; } = [];
    public byte[]? Salt { get; private set; }
    public Argon2idParams? Argon2idParams { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public Guid UserId { get; private set; }
    public User User { get; private set; } = null!;

    public RecoveryMethod(
        Guid id,
        RecoveryMethodType recoveryMethodType,
        byte[] encryptedRecoveryData,
        byte[]? salt,
        Argon2idParams? argon2idParams,
        Guid userId)
    {
        if (recoveryMethodType == RecoveryMethodType.Secret_Recovery)
        {
            if (argon2idParams is null)
                throw new ArgumentException("Secret recovery requires Argon2id parameters.", nameof(argon2idParams));
            if (salt is null)
                throw new ArgumentException("Secret recovery requires a salt.", nameof(salt));
            Argon2idParams.ValidateSalt(salt, nameof(salt));
        }

        Id = id;
        RecoveryMethodType = recoveryMethodType;
        EncryptedRecoveryData = encryptedRecoveryData;
        Salt = salt;
        Argon2idParams = argon2idParams;
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
        UserId = userId;
    }
    
    //EF
    private RecoveryMethod()
    {
    }
}