using Microsoft.IdentityModel.Tokens;
using noKeyCloud.Application.Abstractions.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;
using noKeyCloud.Application.Configuration;
using StackExchange.Redis;

namespace noKeyCloud.Infrastructure.Services;

public class JwtProvider(IDistributedCache cache, IOptions<JwtOptions> jwtOptions) : IJwtProvider

{
    public const string SessionIdClaimType = "sid";
    private readonly JwtOptions _options = jwtOptions.Value;
    
    private const string KeyPrefix = "jwt-denylist:";
    private readonly TimeSpan _maxTtl = TimeSpan.FromMinutes(jwtOptions.Value.AccessTokenLifetimeMinutes);
    
    public Task<string> JwtTokenService(Guid? id, bool isAdmin, Guid sessionId)
    {
        var secretKeyString = _options.SecretKey;

        if (string.IsNullOrEmpty(secretKeyString))
        {
            throw new InvalidOperationException("Missing JWT SecretKey environment variable");
        }

        var secretKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKeyString));

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, id.ToString()!),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(SessionIdClaimType, sessionId.ToString())
        };

        if (isAdmin)
        {
            claims = [.. claims, new Claim(ClaimTypes.Role, "admin")];
        }

        var credentials = new SigningCredentials(secretKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.ValidIssuer.FirstOrDefault(),
            audience: _options.ValidAudience.FirstOrDefault(),
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_options.AccessTokenLifetimeMinutes),
            signingCredentials: credentials
        );

        return Task.FromResult(new JwtSecurityTokenHandler().WriteToken(token));
    }
    
    public async Task RevokeAsync(string jti, TimeSpan ttl, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(jti)) return;

        var effectiveTtl = ttl > _maxTtl ? _maxTtl : ttl;
        if (effectiveTtl <= TimeSpan.Zero) return;
 
        await cache.SetStringAsync($"{KeyPrefix}{jti}", "1", new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = effectiveTtl }, cancellationToken);
    }

    public async Task<bool> IsRevokedAsync(string jti, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(jti)) return false;

        var value = await cache.GetStringAsync( $"{KeyPrefix}{jti}", cancellationToken);

        return value != null;
    }
}
