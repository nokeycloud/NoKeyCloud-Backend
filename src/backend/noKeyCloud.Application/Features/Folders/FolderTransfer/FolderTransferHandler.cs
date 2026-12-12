using MediatR;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Contracts.Folders;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Folders.FolderTransfer;

public class FolderTransferHandler(IFolderRepository folderRepository, IUnitOfWork unitOfWork) : IRequestHandler<FolderTransferCommand, Result<TransferFoldersResponse>>
{
    public async Task<Result<TransferFoldersResponse>> Handle(FolderTransferCommand request, CancellationToken cancellationToken)
    {
        try
        {
            if (request.FolderIds.Count == 0)
            {
                return Result<TransferFoldersResponse>.Failure("No folders selected");
            }
            if (request.EncryptedKeys.Count != request.FolderIds.Count)
            {
                return Result<TransferFoldersResponse>.Failure("One encrypted key is required for each folder");
            }

            var destinationFolder = await folderRepository.GetFolderByFolderId(request.DestinationFolderId, cancellationToken);
            if (destinationFolder == null || destinationFolder.UserId != request.UserId)
            {
                return Result<TransferFoldersResponse>.Failure("Destination folder not found or is deleted");
            }

            for (int i = 0; i < request.FolderIds.Count; i++)
            {
                var folderId = request.FolderIds[i];
                var folder = await folderRepository.GetFolderByFolderId(folderId, cancellationToken);
                if (folder == null)
                {
                    return Result<TransferFoldersResponse>.Failure($"Folder with ID {folderId} not found or is deleted");
                }
                if (folder.UserId != request.UserId)
                {
                    return Result<TransferFoldersResponse>.Failure($"Folder with ID {folderId} not found or is deleted");
                }
                if (folder.ParentFolderId == null)
                {
                    return Result<TransferFoldersResponse>.Failure($"Can't transfer root folder {folderId}");
                }
                if (folder.ParentFolderId == request.DestinationFolderId)
                {
                    return Result<TransferFoldersResponse>.Failure($"Folder with ID {folderId} is already in this folder");
                }
                if (await IsInsideFolder(request.DestinationFolderId, folderId, request.UserId, cancellationToken))
                {
                    return Result<TransferFoldersResponse>.Failure($"Can't transfer folder with {folderId} because it would create a circular reference");
                }

                folderRepository.TransferFolder(folderId, request.UserId, request.DestinationFolderId, request.EncryptedKeys[i], cancellationToken);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<TransferFoldersResponse>.Success(new TransferFoldersResponse());
        }
        catch (Exception ex)
        {
            return Result<TransferFoldersResponse>.Failure(ex.Message);
        }
    }

    private async Task<bool> IsInsideFolder(Guid startFolderId, Guid folderId, Guid userId, CancellationToken cancellationToken)
    {
        var currentFolderId = startFolderId;

        while (true)
        {
            if (currentFolderId == folderId)
            {
                return true;
            }

            var currentFolder = await folderRepository.GetByIdAndUserIdAsync(currentFolderId, userId, cancellationToken);
            if (currentFolder?.ParentFolderId == null)
            {
                return false;
            }

            currentFolderId = currentFolder.ParentFolderId.Value;
        }
    }
}
