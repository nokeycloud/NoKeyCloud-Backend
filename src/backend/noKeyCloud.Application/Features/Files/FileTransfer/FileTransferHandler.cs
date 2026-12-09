using MediatR;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Contracts.File;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Files.FileTransfer;

public class FileTransferHandler(IFolderRepository folderRepository, IFileRepository fileRepository, IUnitOfWork unitOfWork) : IRequestHandler<FileTransferCommand, Result<TransferFilesResponse>>
{
    public async Task<Result<TransferFilesResponse>> Handle(FileTransferCommand request, CancellationToken cancellationToken)
    {
        try
        {
            if (request.FileIds.Count == 0)
            {
                return Result<TransferFilesResponse>.Failure("No files selected");
            }
            if (request.DestinationFolderEncryptedKey.Length == 0)
            {
                return Result<TransferFilesResponse>.Failure("Destination folder encrypted key is required");
            }

            var destinationFolder = await folderRepository.GetFolderByFolderId(request.DestinationFolderId, cancellationToken);
            if (destinationFolder == null || destinationFolder.UserId != request.UserId)
            {
                return Result<TransferFilesResponse>.Failure("Destination folder not found or is deleted");
            }

            foreach (var fileId in request.FileIds)
            {
                var file = await fileRepository.GetFileById(fileId, request.UserId, cancellationToken);
                if (file.file == null)
                {
                    return Result<TransferFilesResponse>.Failure($"File with ID {fileId} not found or is deleted");
                }
                if (file.file.UserId != request.UserId)
                {
                    return Result<TransferFilesResponse>.Failure($"Can't transfer file with {fileId} because you are not the owner");
                }
                if (file.file.ParentFolderId == request.DestinationFolderId)
                {
                    return Result<TransferFilesResponse>.Failure($"File with ID {fileId} is already in this folder");
                }

                fileRepository.TransferFile(fileId, request.UserId, request.DestinationFolderId, request.DestinationFolderEncryptedKey, cancellationToken);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<TransferFilesResponse>.Success(new TransferFilesResponse());
        }
        catch (Exception ex)
        {
            return Result<TransferFilesResponse>.Failure(ex.Message);
        }
    }
}
