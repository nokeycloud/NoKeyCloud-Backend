using MediatR;
using noKeyCloud.Contracts.Folders;
using noKeyCloud.Shared.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace noKeyCloud.Application.Features.Folders.TransferFileOrFolder;
public record TransferFileOrFolderCommand(
    Guid userId,
    IReadOnlyList<Guid> fileIds,
    byte[] destinationFolderEncryptedKey,
    IReadOnlyList<Guid> folderIds,
    Guid destinationFolderId
    ) : IRequest<Result<TransferFileOrFolderResponse>>; 
