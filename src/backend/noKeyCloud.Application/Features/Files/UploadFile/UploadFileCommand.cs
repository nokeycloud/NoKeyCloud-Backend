using MediatR;
using noKeyCloud.Contracts.File;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Files.UploadFile;

public record UploadFileCommand
(
    Guid UserId,
    byte[] FileName,
    string MimeType,
    long SizeBytes,
    byte[] EncryptedKey,
    byte[] Checksum,
    string FolderId,
    byte[] FileContent
) : IRequest<Result<UploadFileResponse>>;