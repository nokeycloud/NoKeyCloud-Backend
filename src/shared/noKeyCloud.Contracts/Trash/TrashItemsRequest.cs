namespace noKeyCloud.Contracts.Trash;

public record TrashItemsRequest
{
    public IReadOnlyList<Guid> FileIds { get; init; } = [];
    public IReadOnlyList<Guid> FolderIds { get; init; } = [];
}
