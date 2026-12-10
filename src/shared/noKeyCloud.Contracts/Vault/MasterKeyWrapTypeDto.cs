using System.Text.Json.Serialization;

namespace noKeyCloud.Contracts.Vault;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum MasterKeyWrapTypeDto
{
    OpaquePassword,
    WebAuthn,
    Passphrase
}