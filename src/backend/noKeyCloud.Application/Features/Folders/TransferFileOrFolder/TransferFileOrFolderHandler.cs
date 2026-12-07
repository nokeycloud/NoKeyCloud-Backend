using MediatR;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Contracts.Folders;
using noKeyCloud.Domain.Entities;
using noKeyCloud.Shared.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace noKeyCloud.Application.Features.Folders.TransferFileOrFolder;

public class TransferFileOrFolderHandler(IFolderRepository folderRepository, IFileRepository fileRepository, IUnitOfWork unitOfWork) : IRequestHandler<TransferFileOrFolderCommand, Result<TransferFileOrFolderResponse>>
{
    public async Task<Result<TransferFileOrFolderResponse>> Handle(TransferFileOrFolderCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var destinationFolder = await folderRepository.GetFolderByFolderId(request.destinationFolderId, cancellationToken);
            if (destinationFolder == null || destinationFolder.UserId != request.userId)
            {
                return Result<TransferFileOrFolderResponse>.Failure("Destination folder not found or is deleted");
            }
            
            // Transfer files
            foreach (var fileId in request.fileIds)
            {
                var file = await fileRepository.GetFileById(fileId, request.userId, cancellationToken); 
                if (file.file == null)
                {
                    return Result<TransferFileOrFolderResponse>.Failure($"File with ID {fileId} not found or is deleted");
                }
                
                if(file.file.UserId != request.userId)
                {
                    return Result<TransferFileOrFolderResponse>.Failure($"Can't transfer file with {fileId} because you are not the owner");
                }
                if(file.file.ParentFolderId == request.destinationFolderId)
                {
                    return Result<TransferFileOrFolderResponse>.Failure($"File with ID {fileId} is already in this folder");
                }

                fileRepository.TransferFile(fileId, request.userId, request.destinationFolderId, request.destinationFolderEncryptedKey, cancellationToken);
            }
            //transfer folders
            foreach(var folderId in request.folderIds)
            {
                var folder = await folderRepository.GetFolderByFolderId(folderId, cancellationToken);
                if (folder == null)
                {
                    return Result<TransferFileOrFolderResponse>.Failure($"Folder with ID {folderId} not found or is deleted");
                }
                if(folder.UserId != request.userId)
                {
                    return Result<TransferFileOrFolderResponse>.Failure($"Can't transfer folder with {folderId} because you are not the owner");
                }
                if(folder.ParentFolderId == request.destinationFolderId)
                {
                    return Result<TransferFileOrFolderResponse>.Failure($"Folder with ID {folderId} is already in this folder");
                }
                if(await IsInsideFolder(request.destinationFolderId, folderId, request.userId, cancellationToken))
                {
                    return Result<TransferFileOrFolderResponse>.Failure($"Can't transfer folder with {folderId} because it would create a circular reference");
                }
                if (folder.ParentFolderId == null)
                {
                    return Result<TransferFileOrFolderResponse>.Failure($"Can't transfer root folder {folderId}");
                }
                folderRepository.TransferFolder(folderId, request.userId, request.destinationFolderId, request.destinationFolderEncryptedKey, cancellationToken);

            }
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<TransferFileOrFolderResponse>.Success(new TransferFileOrFolderResponse());
        }
        catch (Exception ex)
        {
            return Result<TransferFileOrFolderResponse>.Failure(ex.Message);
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