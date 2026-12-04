using MediatR;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Trash.EmptyTrash;

public class EmptyTrashHandler(ITrashRepository trashRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<EmptyTrashCommand, Result>
{
    public async Task<Result> Handle(EmptyTrashCommand command, CancellationToken cancellationToken)
    {
        var outcome = await trashRepository.EmptyTrash(command.UserId, cancellationToken);

        if (!outcome.Success)
            return Result.Failure(outcome.Error ?? "The trash could not be emptied.");

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

