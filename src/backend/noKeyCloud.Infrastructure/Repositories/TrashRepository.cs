using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Contracts.Trash;
using noKeyCloud.Domain.Entities;
using File = noKeyCloud.Domain.Entities.File;

namespace noKeyCloud.Infrastructure.Repositories;

public class TrashRepository : ITrashRepository
{
    private const string FileExtension = ".nkc";
    private readonly DataContext _context;
    private readonly ILogger<TrashRepository> _logger;
    private readonly string _baseStoragePath;

    public TrashRepository(DataContext context, ILogger<TrashRepository> logger)
    {
        _context = context;
        _logger = logger;

        var envPath = Environment.GetEnvironmentVariable("BASE_UPLOAD_STORAGE_PATH");
        if (string.IsNullOrWhiteSpace(envPath))
        {
            throw new InvalidOperationException("Required environment variable 'BASE_UPLOAD_STORAGE_PATH' is missing or empty. Configure 'BASE_UPLOAD_STORAGE_PATH' before starting the application.");
        }
        _baseStoragePath = envPath;
    }

    public async Task<IReadOnlyList<TrashItem>> GetTrashItems(Guid userId, CancellationToken cancellationToken)
    {
        var trashFolder = await GetTrashFolderAsync(userId, cancellationToken);
        if (trashFolder is null) return [];

        var folders = await _context.Folders.Where(f => f.UserId == userId).ToListAsync(cancellationToken);
        var files = await _context.Files.Where(f => f.UserId == userId).ToListAsync(cancellationToken);

        var childrenByParent = BuildChildrenMap(folders);
        var trashedFolders = folders.Where(f => f.ParentFolderId == trashFolder.Id && !f.IsTrash).ToList();
        var trashedFiles = files.Where(f => f.ParentFolderId == trashFolder.Id).ToList();

        var items = new List<TrashItem>(trashedFiles.Count + trashedFolders.Count);

        items.AddRange(trashedFiles.Select(f => new TrashItem(
            f.Id,
            f.EncryptedName,
            f.EncryptedKey,
            f.MimeType,
            f.SizeBytes,
            TrashType.File,
            f.TrashedAt ?? DateTime.UtcNow)));

        foreach (var folder in trashedFolders)
        {
            var subtree = new HashSet<Guid>();
            CollectSubtreeIds(childrenByParent, folder.Id, subtree);
            var size = files.Where(f => subtree.Contains(f.ParentFolderId)).Sum(f => f.SizeBytes);

            items.Add(new TrashItem(
                folder.Id,
                folder.EncryptedName,
                folder.EncryptedKey,
                null,
                size,
                TrashType.Folder,
                folder.TrashedAt ?? DateTime.UtcNow));
        }

        return items.OrderByDescending(i => i.TrashedAt).ToList();
    }

    public async Task<TrashOperationOutcome> MoveToTrash(
        Guid userId,
        IReadOnlyList<Guid> fileIds,
        IReadOnlyList<Guid> folderIds,
        CancellationToken cancellationToken)
    {
        var requestedFiles = fileIds.Distinct().ToList();
        var requestedFolders = folderIds.Distinct().ToList();

        if (requestedFiles.Count == 0 && requestedFolders.Count == 0)
            return TrashOperationOutcome.Fail("No file or folder ids provided.");

        var trashFolder = await GetTrashFolderAsync(userId, cancellationToken);
        if (trashFolder is null)
            return TrashOperationOutcome.Fail("Trash folder is missing for this user.");

        var folders = await _context.Folders.Where(f => f.UserId == userId).ToListAsync(cancellationToken);
        var byId = folders.ToDictionary(f => f.Id);
        var childrenByParent = BuildChildrenMap(folders);

        var foldersToMove = new List<Folder>();
        var requestedFolderSet = requestedFolders.ToHashSet();

        foreach (var folderId in requestedFolders)
        {
            if (!byId.TryGetValue(folderId, out var folder))
                return TrashOperationOutcome.Fail("Folder not found.");

            if (folder.IsTrash)
                return TrashOperationOutcome.Fail("The trash folder cannot be moved to the trash.");

            if (folder.ParentFolderId is null)
                return TrashOperationOutcome.Fail("The root folder cannot be moved to the trash.");

            if (IsFolderInTrash(byId, folder))
                continue;

            if (HasAncestorIn(byId, folder.ParentFolderId, requestedFolderSet))
                continue;

            foldersToMove.Add(folder);
        }

        var files = await _context.Files
            .Where(f => f.UserId == userId && requestedFiles.Contains(f.Id))
            .ToListAsync(cancellationToken);

        if (files.Count != requestedFiles.Count)
            return TrashOperationOutcome.Fail("Some files do not exist or do not belong to you.");

        var movedFolderIds = foldersToMove.Select(f => f.Id).ToHashSet();

        var filesToMove = files
            .Where(f => !IsFileInTrash(byId, f) && !HasAncestorIn(byId, f.ParentFolderId, movedFolderIds))
            .ToList();

        foreach (var folder in foldersToMove)
            folder.MoveToTrash(trashFolder.Id);

        foreach (var file in filesToMove)
            file.MoveToTrash(trashFolder.Id);

        return TrashOperationOutcome.Ok();
    }

    public async Task<TrashOperationOutcome> Restore(
        Guid userId,
        IReadOnlyList<Guid> fileIds,
        IReadOnlyList<Guid> folderIds,
        Guid? targetFolderId,
        CancellationToken cancellationToken)
    {
        var requestedFiles = fileIds.Distinct().ToList();
        var requestedFolders = folderIds.Distinct().ToList();

        if (requestedFiles.Count == 0 && requestedFolders.Count == 0)
            return TrashOperationOutcome.Fail("No file or folder ids provided.");

        var folders = await _context.Folders.Where(f => f.UserId == userId).ToListAsync(cancellationToken);
        var byId = folders.ToDictionary(f => f.Id);

        var root = folders.FirstOrDefault(f => f.ParentFolderId is null && !f.IsTrash);
        if (root is null)
            return TrashOperationOutcome.Fail("Root folder not found.");

        var trashFolder = folders.FirstOrDefault(f => f.IsTrash);
        if (trashFolder is null)
            return TrashOperationOutcome.Fail("Trash folder is missing for this user.");

        Folder? explicitTarget = null;
        if (targetFolderId.HasValue)
        {
            if (!byId.TryGetValue(targetFolderId.Value, out explicitTarget))
                return TrashOperationOutcome.Fail("Target folder not found.");

            if (IsFolderInTrash(byId, explicitTarget))
                return TrashOperationOutcome.Fail("Items cannot be restored into the trash folder.");
        }

        var files = await _context.Files
            .Where(f => f.UserId == userId && requestedFiles.Contains(f.Id))
            .ToListAsync(cancellationToken);

        if (files.Count != requestedFiles.Count)
            return TrashOperationOutcome.Fail("Some files do not exist or do not belong to you.");

        if (files.Any(f => f.ParentFolderId != trashFolder.Id))
            return TrashOperationOutcome.Fail("Some files are not in the trash.");

        var foldersToRestore = new List<Folder>();
        foreach (var folderId in requestedFolders)
        {
            if (!byId.TryGetValue(folderId, out var folder))
                return TrashOperationOutcome.Fail("Folder not found.");

            if (folder.IsTrash || folder.ParentFolderId != trashFolder.Id)
                return TrashOperationOutcome.Fail("Some folders are not in the trash.");

            foldersToRestore.Add(folder);
        }

        foreach (var file in files)
            file.Restore(ResolveRestoreTarget(file.PreviousFolderId, explicitTarget, root, byId));

        foreach (var folder in foldersToRestore)
            folder.Restore(ResolveRestoreTarget(folder.PreviousFolderId, explicitTarget, root, byId));

        return TrashOperationOutcome.Ok();
    }

    public async Task<TrashOperationOutcome> HardDelete(
        Guid userId,
        IReadOnlyList<Guid> fileIds,
        IReadOnlyList<Guid> folderIds,
        CancellationToken cancellationToken)
    {
        var requestedFiles = fileIds.Distinct().ToList();
        var requestedFolders = folderIds.Distinct().ToList();

        if (requestedFiles.Count == 0 && requestedFolders.Count == 0)
            return TrashOperationOutcome.Fail("No file or folder ids provided.");

        var folders = await _context.Folders.Where(f => f.UserId == userId).ToListAsync(cancellationToken);
        var byId = folders.ToDictionary(f => f.Id);
        var childrenByParent = BuildChildrenMap(folders);

        var trashFolder = folders.FirstOrDefault(f => f.IsTrash);
        if (trashFolder is null)
            return TrashOperationOutcome.Fail("Trash folder is missing for this user.");

        var folderIdsToDelete = new HashSet<Guid>();
        foreach (var folderId in requestedFolders)
        {
            if (!byId.TryGetValue(folderId, out var folder))
                return TrashOperationOutcome.Fail("Folder not found.");

            if (folder.IsTrash || folder.ParentFolderId != trashFolder.Id)
                return TrashOperationOutcome.Fail("Some folders are not in the trash.");

            CollectSubtreeIds(childrenByParent, folder.Id, folderIdsToDelete);
        }

        var files = await _context.Files
            .Where(f => f.UserId == userId && (requestedFiles.Contains(f.Id) || folderIdsToDelete.Contains(f.ParentFolderId)))
            .ToListAsync(cancellationToken);

        var requestedFileEntities = files.Where(f => requestedFiles.Contains(f.Id)).ToList();
        if (requestedFileEntities.Count != requestedFiles.Count)
            return TrashOperationOutcome.Fail("Some files do not exist or do not belong to you.");

        if (requestedFileEntities.Any(f => f.ParentFolderId != trashFolder.Id))
            return TrashOperationOutcome.Fail("Some files are not in the trash.");

        if (!TryDeleteContent(files, out var error))
            return TrashOperationOutcome.Fail(error!);

        _context.Files.RemoveRange(files);

        var foldersToDelete = folderIdsToDelete
            .Where(byId.ContainsKey)
            .Select(id => byId[id])
            .OrderByDescending(f => GetDepth(byId, f))
            .ToList();

        _context.Folders.RemoveRange(foldersToDelete);

        return TrashOperationOutcome.Ok();
    }

    public async Task<TrashOperationOutcome> EmptyTrash(Guid userId, CancellationToken cancellationToken)
    {
        var trashFolder = await GetTrashFolderAsync(userId, cancellationToken);
        if (trashFolder is null) return TrashOperationOutcome.Ok();

        var folders = await _context.Folders.Where(f => f.UserId == userId).ToListAsync(cancellationToken);
        var byId = folders.ToDictionary(f => f.Id);
        var childrenByParent = BuildChildrenMap(folders);

        var topLevelFolders = folders.Where(f => f.ParentFolderId == trashFolder.Id).ToList();
        var folderIdsToDelete = new HashSet<Guid>();

        foreach (var folder in topLevelFolders)
            CollectSubtreeIds(childrenByParent, folder.Id, folderIdsToDelete);

        var files = await _context.Files
            .Where(f => f.UserId == userId && (f.ParentFolderId == trashFolder.Id || folderIdsToDelete.Contains(f.ParentFolderId)))
            .ToListAsync(cancellationToken);

        if (!TryDeleteContent(files, out var error))
            return TrashOperationOutcome.Fail(error!);

        _context.Files.RemoveRange(files);

        var foldersToDelete = folderIdsToDelete
            .Where(byId.ContainsKey)
            .Select(id => byId[id])
            .OrderByDescending(f => GetDepth(byId, f))
            .ToList();

        _context.Folders.RemoveRange(foldersToDelete);

        return TrashOperationOutcome.Ok();
    }

    private async Task<Folder?> GetTrashFolderAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _context.Folders.FirstOrDefaultAsync(f => f.UserId == userId && f.IsTrash, cancellationToken);
    }

    private bool TryDeleteContent(IEnumerable<File> files, out string? error)
    {
        error = null;

        foreach (var file in files)
        {
            try
            {
                System.IO.File.Delete(GetFullPath(file));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(ex, "Could not delete the content of file {FileId}.", file.Id);
                error = "The file content could not be deleted. Try again later.";
                return false;
            }
        }

        return true;
    }

    private string GetFullPath(File file)
    {
        return Path.Combine(_baseStoragePath, $"{file.Id}{FileExtension}");
    }

    private static Guid ResolveRestoreTarget(
        Guid? previousFolderId,
        Folder? explicitTarget,
        Folder root,
        IReadOnlyDictionary<Guid, Folder> byId)
    {
        if (explicitTarget is not null)
            return explicitTarget.Id;

        if (previousFolderId is Guid previous &&
            byId.TryGetValue(previous, out var folder) &&
            !IsFolderInTrash(byId, folder))
        {
            return previous;
        }

        return root.Id;
    }

    private static bool IsFileInTrash(IReadOnlyDictionary<Guid, Folder> byId, File file)
    {
        return file.IsInTrash || IsFolderIdInTrash(byId, file.ParentFolderId);
    }

    private static bool IsFolderIdInTrash(IReadOnlyDictionary<Guid, Folder> byId, Guid folderId)
    {
        return byId.TryGetValue(folderId, out var folder) && IsFolderInTrash(byId, folder);
    }

    private static bool IsFolderInTrash(IReadOnlyDictionary<Guid, Folder> byId, Folder folder)
    {
        var visited = new HashSet<Guid>();
        Folder? current = folder;

        while (current is not null && visited.Add(current.Id))
        {
            if (current.IsTrash || current.IsInTrash)
                return true;

            current = current.ParentFolderId is Guid parentId && byId.TryGetValue(parentId, out var parent)
                ? parent
                : null;
        }

        return false;
    }

    private static bool HasAncestorIn(IReadOnlyDictionary<Guid, Folder> byId, Guid? startId, HashSet<Guid> ids)
    {
        var visited = new HashSet<Guid>();
        Guid? current = startId;

        while (current is Guid id && visited.Add(id))
        {
            if (ids.Contains(id))
                return true;

            current = byId.TryGetValue(id, out var folder) ? folder.ParentFolderId : null;
        }

        return false;
    }

    private static Dictionary<Guid, List<Folder>> BuildChildrenMap(IEnumerable<Folder> folders)
    {
        return folders
            .Where(f => f.ParentFolderId.HasValue)
            .GroupBy(f => f.ParentFolderId!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());
    }

    private static void CollectSubtreeIds(
        IReadOnlyDictionary<Guid, List<Folder>> childrenByParent,
        Guid rootId,
        HashSet<Guid> result)
    {
        var stack = new Stack<Guid>();
        var visited = new HashSet<Guid>();
        stack.Push(rootId);

        while (stack.Count > 0)
        {
            var id = stack.Pop();
            if (!visited.Add(id)) continue;

            result.Add(id);

            if (childrenByParent.TryGetValue(id, out var children))
                foreach (var child in children)
                    stack.Push(child.Id);
        }
    }

    private static int GetDepth(IReadOnlyDictionary<Guid, Folder> byId, Folder folder)
    {
        var depth = 0;
        var visited = new HashSet<Guid>();
        var current = folder;

        while (current?.ParentFolderId is Guid parentId &&
               visited.Add(current.Id) &&
               byId.TryGetValue(parentId, out var parent))
        {
            depth++;
            current = parent;
        }

        return depth;
    }
}
