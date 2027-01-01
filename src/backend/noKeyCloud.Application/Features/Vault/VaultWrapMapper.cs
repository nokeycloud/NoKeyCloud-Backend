using noKeyCloud.Contracts.Vault;
using noKeyCloud.Domain.Entities;
using noKeyCloud.Domain.Enums;

namespace noKeyCloud.Application.Features.Vault;

internal static class VaultWrapMapper
{
    public static MasterKeyWrapType ToDomain(MasterKeyWrapTypeDto dto) => dto switch
    {
        MasterKeyWrapTypeDto.OpaquePassword => MasterKeyWrapType.OpaquePassword,
        MasterKeyWrapTypeDto.WebAuthn => MasterKeyWrapType.WebAuthn,
        MasterKeyWrapTypeDto.Passphrase => MasterKeyWrapType.Passphrase,
        _ => throw new ArgumentOutOfRangeException(nameof(dto), dto, "Unsupported master key wrap type.")
    };

    public static MasterKeyWrapTypeDto ToDto(MasterKeyWrapType type) => type switch
    {
        MasterKeyWrapType.OpaquePassword => MasterKeyWrapTypeDto.OpaquePassword,
        MasterKeyWrapType.WebAuthn => MasterKeyWrapTypeDto.WebAuthn,
        MasterKeyWrapType.Passphrase => MasterKeyWrapTypeDto.Passphrase,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unsupported master key wrap type.")
    };

    public static GetWrapResponse ToResponse(MasterKeyWrap wrap) => new(
        wrap.Id,
        ToDto(wrap.Type),
        wrap.WrappedMasterKey,
        wrap.Salt,
        wrap.Argon2idParams is null
            ? null
            : new Argon2idParamsDto(
                wrap.Argon2idParams.MemorySizeKiB,
                wrap.Argon2idParams.Iterations,
                wrap.Argon2idParams.Parallelism));
}