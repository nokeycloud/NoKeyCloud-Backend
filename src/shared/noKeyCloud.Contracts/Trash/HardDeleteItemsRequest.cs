namespace noKeyCloud.Contracts.Trash;

public record HardDeleteItemsRequest
{
    public IReadOnlyList<Guid> FileIds { get; init; } = [];
    public IReadOnlyList<Guid> FolderIds { get; init; } = [];
}
