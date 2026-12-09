using MediatR;
using noKeyCloud.Contracts.Folders;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Folders.FolderTransfer;

public record FolderTransferCommand(
    Guid UserId,
    IReadOnlyList<Guid> FolderIds,
    byte[] DestinationFolderEncryptedKey,
    Guid DestinationFolderId) : IRequest<Result<TransferFoldersResponse>>;
