namespace noKeyCloud.Contracts.Trash;

public record RestoreItemsRequest
{
    public IReadOnlyList<Guid> FileIds { get; init; } = [];
    public IReadOnlyList<Guid> FolderIds { get; init; } = [];

    public Guid? TargetFolderId { get; init; }
}
