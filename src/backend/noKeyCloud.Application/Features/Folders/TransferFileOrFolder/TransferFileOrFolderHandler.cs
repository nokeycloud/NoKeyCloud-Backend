using MediatR;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Contracts.Folders;
using noKeyCloud.Shared.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace noKeyCloud.Application.Features.Folders.TransferFileOrFolder;

public class TransferFileOrFolderHandler(IFolderRepository folderRepository, IFileRepository fileRepository) : IRequestHandler<TransferFileOrFolderCommand, Result<TransferFileOrFolderResponse>>
{
    public async Task<Result<TransferFileOrFolderResponse>> Handle(TransferFileOrFolderCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var destinationFolder = await folderRepository.GetFolderByFolderId(request.destinationFolderId, cancellationToken);
            if (destinationFolder == null)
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
                fileRepository.TransferFile(fileId, request.userId, request.destinationFolderId, cancellationToken);
            }
            return Result<TransferFileOrFolderResponse>.Success(new TransferFileOrFolderResponse());
        }
        catch (Exception ex)
        {
            return Result<TransferFileOrFolderResponse>.Failure(ex.Message);
        }
    }
}