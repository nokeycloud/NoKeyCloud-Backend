namespace noKeyCloud.Contracts.Trash;

public record GetTrashResponse(IEnumerable<TrashItem> Items);
