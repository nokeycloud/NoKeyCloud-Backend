using MediatR;
using noKeyCloud.Contracts.File;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Files.FileTransfer;

public record FileTransferCommand(
    Guid UserId,
    IReadOnlyList<Guid> FileIds,
    byte[] DestinationFolderEncryptedKey,
    Guid DestinationFolderId) : IRequest<Result<TransferFilesResponse>>;
