namespace noKeyCloud.Contracts.File;

public record TransferFilesRequest(
    IReadOnlyList<Guid> FileIds,
    IReadOnlyList<byte[]> EncryptedKeys,
    Guid DestinationFolderId);
