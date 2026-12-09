namespace noKeyCloud.Contracts.Folders;

public record TransferFoldersRequest(
    IReadOnlyList<Guid> FolderIds,
    byte[] DestinationFolderEncryptedKey,
    Guid DestinationFolderId);
