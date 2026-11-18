using MediatR;
using noKeyCloud.Contracts.File;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Files.DownloadFile { }
public record DownloadFileCommand(
    Guid userId,
    Guid fileId

    ) : IRequest<Result<DownloadFileResponse>>;
