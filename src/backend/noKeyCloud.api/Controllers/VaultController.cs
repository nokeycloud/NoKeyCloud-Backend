using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using noKeyCloud.Application.Features.Vault.CreateMasterKeyWrap;
using noKeyCloud.Application.Features.Vault.DeleteMasterKeyWrap;
using noKeyCloud.Application.Features.Vault.GetMasterKeyWrap;
using noKeyCloud.Application.Features.Vault.GetMasterKeyWraps;
using noKeyCloud.Contracts.Vault;

namespace noKeyCloud.api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class VaultController(IMediator mediator) : ControllerBase
{
    [HttpGet("wrap/{type}")]
    [Authorize]
    public async Task<IActionResult> GetWrap([FromRoute] MasterKeyWrapTypeDto type)
    {
        if (!Enum.IsDefined(type))
        {
            return BadRequest("Invalid master key wrap type.");
        }
        
        var userIdClaim = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized("User context is invalid.");
        }
        
        var result = await mediator.Send(new GetMasterKeyWrapQuery(userId, type));
        
        if (result.IsSuccess)
        {
            return Ok(result.Value);
        }
        
        return NotFound(result.Error);
    }
    
    [HttpGet("wraps")]
    [Authorize]
    public async Task<IActionResult> GetWraps()
    {
        var userIdClaim = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized("User context is invalid.");
        }
        
        var result = await mediator.Send(new GetMasterKeyWrapsQuery(userId));

        if (result.IsSuccess)
        {
            return Ok(result.Value);
        }
        
        return NotFound(result.Error);
    }
    
    [HttpPost("createWrap")]
    [Authorize]
    public async Task<IActionResult> CreateWrap([FromBody] CreateWrapRequest request)
    {
        if (!Enum.IsDefined(request.Type))
        {
            return BadRequest("Invalid master key wrap type.");
        }
        
        var userIdClaim = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized("User context is invalid.");
        }

        var command = new CreateMasterKeyWrapCommand(
            userId,
            request.Type,
            request.EncryptedMasterKey,
            request.KeySalt,
            request.Argon2idParams,
            request.WebAuthnCredentialId);
        
        var result = await mediator.Send(command);

        if (result.IsSuccess)
        {
            return Ok(result.Value);
        }
        
        return BadRequest(result.Error);
    }

    [HttpDelete("wrap/{id:guid}")]
    [Authorize]
    public async Task<IActionResult> DeleteWrap([FromRoute] Guid id)
    {
        var userIdClaim = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized("User context is invalid.");
        }

        var result = await mediator.Send(new DeleteMasterKeyWrapCommand(userId, id));

        if (result.IsSuccess)
        {
            return NoContent();
        }
        
        return result.Error == "Master key wrap not found."
            ? NotFound(result.Error) : BadRequest(result.Error);
    }
}