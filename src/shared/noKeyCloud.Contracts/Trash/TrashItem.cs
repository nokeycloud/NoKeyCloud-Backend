namespace noKeyCloud.Contracts.Trash;

public record TrashItem(
    Guid Id,
    byte[] EncryptedName,
    byte[] EncryptedKey,
    string? MimeType,
    long SizeBytes,
    TrashType Type,
    DateTime TrashedAt);
