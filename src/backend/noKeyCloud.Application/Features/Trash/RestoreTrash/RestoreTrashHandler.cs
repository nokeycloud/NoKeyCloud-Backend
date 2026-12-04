using MediatR;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Trash.RestoreTrash;

public class RestoreTrashHandler(ITrashRepository trashRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<RestoreTrashCommand, Result>
{
    public async Task<Result> Handle(RestoreTrashCommand command, CancellationToken cancellationToken)
    {
        var outcome = await trashRepository.Restore(
            command.UserId,
            command.FileIds,
            command.FolderIds,
            command.TargetFolderId,
            cancellationToken);

        if (!outcome.Success)
            return Result.Failure(outcome.Error ?? "The items could not be restored.");

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

