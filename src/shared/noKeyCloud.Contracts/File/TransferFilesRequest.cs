namespace noKeyCloud.Contracts.File;

public record TransferFilesRequest(
    IReadOnlyList<Guid> FileIds,
    byte[] DestinationFolderEncryptedKey,
    Guid DestinationFolderId);
