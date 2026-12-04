using MediatR;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Contracts.File;
using System.Text;
using noKeyCloud.Shared.Common;
using File = noKeyCloud.Domain.Entities.File;

namespace noKeyCloud.Application.Features.Files.CreateFile;

public class CreateFileHandler(IFileRepository fileRepository, IUserRepository userRepository, IFolderRepository folderRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateFileCommand, Result<CreateFileResponse>>
{
    public async Task<Result<CreateFileResponse>> Handle(CreateFileCommand request, CancellationToken cancellationToken)
    {
        Guid folderId;
        Guid userId;
        Guid fileId = Guid.NewGuid();
        long fileSize = 0;

        try
        {
            folderId = Guid.Parse(request.FolderId);
            userId = request.UserId;
        }
        catch (Exception)
        {
            return Result<CreateFileResponse>.Failure("Wrong id format");
        }

        var folder = await folderRepository.GetFolderByFolderId(folderId, cancellationToken);
        var user = await userRepository.GetUserByUserId(userId, cancellationToken);

        if (user == null) return Result<CreateFileResponse>.Failure("User not found");
        if (folder == null) return Result<CreateFileResponse>.Failure("Folder not found");
        if (folder.UserId != userId) return Result<CreateFileResponse>.Failure("Folder not found");
        if (await folderRepository.IsInTrashAsync(folder.Id, userId, cancellationToken))
            return Result<CreateFileResponse>.Failure("Folder is in the trash.");

        try
        {
            var file = new File(fileId, request.FileName, request.MimeType, fileSize, "/", request.EncryptedKey, request.Checksum,
                folderId, userId);

            file.InitAdditionalData(folder, user);

            await fileRepository.CreateFile(file, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (Exception e)
        {
            return Result<CreateFileResponse>.Failure(e.Message);
        }

        var response = new CreateFileResponse(fileId);

        return Result<CreateFileResponse>.Success(response);
    }
}
