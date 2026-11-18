using MediatR;
using noKeyCloud.Contracts.File;
using noKeyCloud.Shared.Common;

namespace noKeyCloud.Application.Features.Files.SoftDeleteFile;

public record SoftDeleteFileCommand(
    Guid userId,
    Guid fileId

) : IRequest<Result<SoftDeleteFileResponse>>;