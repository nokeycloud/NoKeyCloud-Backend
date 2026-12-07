using System;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace noKeyCloud.Contracts.Folders;
public record TransferFileOrFolderRequest(
    IReadOnlyList<Guid>? fileIds,
    byte[] destinationFolderEncryptedKey,
    IReadOnlyList<Guid>? folderIds,
    Guid destinationFolderId
    );
