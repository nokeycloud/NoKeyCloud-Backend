using MediatR;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Shared.Common;
using noKeyCloud.Contracts.Trash;

namespace noKeyCloud.Application.Features.Trash.ListTrash;

public class ListTrashHandler(ITrashRepository trashRepository)
    : IRequestHandler<ListTrashQuery, Result<GetTrashResponse>>
{
    public async Task<Result<GetTrashResponse>> Handle(
        ListTrashQuery request, CancellationToken cancellationToken)
    {
        try
        {
            var items = await trashRepository.GetTrashItems(request.UserId, cancellationToken);

            return Result<GetTrashResponse>.Success(new GetTrashResponse(items));
        }
        catch (Exception ex)
        {
            return Result<GetTrashResponse>.Failure(ex.Message);
        }
    }
}

