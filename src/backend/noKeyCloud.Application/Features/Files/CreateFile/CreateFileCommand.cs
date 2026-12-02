using MediatR;
using noKeyCloud.Contracts.File;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Files.CreateFile;

public record CreateFileCommand
(
    Guid UserId,
    byte[] FileName,
    string MimeType,
    byte[] EncryptedKey,
    byte[] Checksum,
    string FolderId
    ) : IRequest<Result<CreateFileResponse>>;