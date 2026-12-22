using MediatR;
using noKeyCloud.Contracts.File;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Files.FileTransfer;

public record FileTransferCommand(
    Guid UserId,
    IReadOnlyList<Guid> FileIds,
    IReadOnlyList<byte[]> EncryptedKeys,
    Guid DestinationFolderId) : IRequest<Result<TransferFilesResponse>>;
