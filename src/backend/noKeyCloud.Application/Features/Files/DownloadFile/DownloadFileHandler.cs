using MediatR;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Contracts.File;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Files.DownloadFile
{
    public class DownloadFileHandler(IFileRepository fileRepository, IMediator mediator) : IRequestHandler<DownloadFileCommand, Result<DownloadFileResponse>>
    {
        public async Task<Result<DownloadFileResponse>> Handle(DownloadFileCommand request, CancellationToken cancellationToken)
        {
            try
            {
                var response = await fileRepository.GetFileById(request.fileId, request.userId, cancellationToken);

                var answer = new DownloadFileResponse
                (
                    fileId: response.file.Id,
                    fileContent: response.content,
                    MimeType: response.file.MimeType,
                    EncryptedName: response.file.EncryptedName,
                    EncryptedKey: response.file.EncryptedKey,
                    Checksum: response.file.Checksum
                );

                return Result<DownloadFileResponse>.Success(answer);
            }
            catch (Exception ex)
            {
                return Result<DownloadFileResponse>.Failure(ex.Message);
            }
        }
    }
}
