namespace noKeyCloud.Application.Abstractions.Repositories;

public record TrashOperationOutcome(bool Success, string? Error)
{
    public static TrashOperationOutcome Ok() => new(true, null);

    public static TrashOperationOutcome Fail(string error) => new(false, error);
}
