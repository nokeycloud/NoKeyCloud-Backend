using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using noKeyCloud.Application.Features.Trash.EmptyTrash;
using noKeyCloud.Application.Features.Trash.HardDeleteItems;
using noKeyCloud.Application.Features.Trash.ListTrash;
using noKeyCloud.Application.Features.Trash.RestoreTrash;
using noKeyCloud.Application.Features.Trash.TrashItems;
using noKeyCloud.Contracts.Trash;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace noKeyCloud.api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TrashController : ControllerBase
{
    private readonly IMediator _mediator;

    public TrashController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Authorize]
    [HttpPost("items")]
    public async Task<IActionResult> MoveToTrash([FromBody] TrashItemsRequest request)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized("Invalid token claims");

        var result = await _mediator.Send(new TrashItemsCommand(request.FileIds, request.FolderIds, userId));

        return result.IsSuccess ? Ok() : BadRequest(result.Error);
    }

    [Authorize]
    [HttpGet("items")]
    public async Task<IActionResult> ListTrash()
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized("Invalid token claims");

        var result = await _mediator.Send(new ListTrashQuery(userId));

        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }

    [Authorize]
    [HttpPost("items/restore")]
    public async Task<IActionResult> Restore([FromBody] RestoreItemsRequest request)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized("Invalid token claims");

        var result = await _mediator.Send(new RestoreTrashCommand(
            userId,
            request.FileIds,
            request.FolderIds,
            request.TargetFolderId));

        return result.IsSuccess ? Ok() : BadRequest(result.Error);
    }

    [Authorize]
    [HttpPost("items/hard-delete")]
    public async Task<IActionResult> HardDelete([FromBody] HardDeleteItemsRequest request)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized("Invalid token claims");

        var result = await _mediator.Send(new HardDeleteItemsCommand(
            userId,
            request.FileIds,
            request.FolderIds));

        return result.IsSuccess ? Ok() : BadRequest(result.Error);
    }

    [Authorize]
    [HttpDelete]
    public async Task<IActionResult> EmptyTrash()
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized("Invalid token claims");

        var result = await _mediator.Send(new EmptyTrashCommand(userId));

        return result.IsSuccess ? Ok() : BadRequest(result.Error);
    }

    private bool TryGetUserId(out Guid userId)
    {
        var userIdClaim = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(userIdClaim, out userId);
    }
}
