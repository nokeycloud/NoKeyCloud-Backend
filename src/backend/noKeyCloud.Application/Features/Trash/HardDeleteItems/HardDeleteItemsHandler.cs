using MediatR;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Trash.HardDeleteItems;

public class HardDeleteItemsHandler(ITrashRepository trashRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<HardDeleteItemsCommand, Result>
{
    public async Task<Result> Handle(HardDeleteItemsCommand command, CancellationToken cancellationToken)
    {
        var outcome = await trashRepository.HardDelete(
            command.UserId,
            command.FileIds,
            command.FolderIds,
            cancellationToken);

        if (!outcome.Success)
            return Result.Failure(outcome.Error ?? "The items could not be deleted.");

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

