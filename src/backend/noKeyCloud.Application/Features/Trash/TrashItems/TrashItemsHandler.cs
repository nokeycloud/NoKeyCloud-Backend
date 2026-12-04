using MediatR;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Trash.TrashItems;

public class TrashItemsHandler(ITrashRepository trashRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<TrashItemsCommand, Result>
{
    public async Task<Result> Handle(TrashItemsCommand request, CancellationToken cancellationToken)
    {
        var outcome = await trashRepository.MoveToTrash(
            request.UserId,
            request.FileIds,
            request.FolderIds,
            cancellationToken);

        if (!outcome.Success)
            return Result.Failure(outcome.Error ?? "The items could not be moved to the trash.");

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

