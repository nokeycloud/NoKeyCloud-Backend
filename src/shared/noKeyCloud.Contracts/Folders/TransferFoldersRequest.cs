namespace noKeyCloud.Contracts.Folders;

public record TransferFoldersRequest(
    IReadOnlyList<Guid> FolderIds,
    IReadOnlyList<byte[]> EncryptedKeys,
    Guid DestinationFolderId);
