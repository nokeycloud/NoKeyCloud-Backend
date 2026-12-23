using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using noKeyCloud.Application.Abstractions.Services;
using noKeyCloud.Application.Security.Models;

namespace noKeyCloud.Infrastructure.Services;

public class MemoryRefreshTokenProvider : IRefreshTokenProvider
{
    private readonly Lock _lock = new();
    
    private readonly Dictionary<(Guid UserId, Guid SessionId), Session> _sessions = new();

    private record Session(byte[] TokenHash, DateTimeOffset ExpiresAt);

    public string GenerateRefreshToken()
    {
        var randomNumber = new byte[32];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomNumber);
        return WebEncoders.Base64UrlEncode(randomNumber);
    }

    private static byte[] HashToken(string rawToken)
    {
        return SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
    }

    public Task StoreRefreshTokenAsync(
        Guid userId,
        Guid sessionId,
        string refreshToken,
        TimeSpan expiry,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var tokenHash = HashToken(refreshToken);
        var sessionKey = (userId, sessionId);
        var expiresAt = DateTimeOffset.UtcNow.Add(expiry);

        lock (_lock)
        {
            _sessions[sessionKey] = new Session(tokenHash, expiresAt);
        }

        return Task.CompletedTask;
    }

    public Task<RefreshTokenInfo?> FindByTokenAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrEmpty(refreshToken)) return Task.FromResult<RefreshTokenInfo?>(null);

        var tokenHash = HashToken(refreshToken);

        lock (_lock)
        {
            (Guid UserId, Guid SessionId) key = default;
            
            foreach (var session in _sessions)
            {
                if (!CryptographicOperations.FixedTimeEquals(session.Value.TokenHash, tokenHash)) continue;

                if (session.Value.ExpiresAt <= DateTimeOffset.UtcNow)
                {
                    key = session.Key;
                    break;
                }
                return Task.FromResult<RefreshTokenInfo?>(new RefreshTokenInfo(session.Key.UserId, session.Key.SessionId));
            }
            if(key != default) _sessions.Remove(key);
            return Task.FromResult<RefreshTokenInfo?>(null);
        }
    }

    public Task RevokeSessionAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_lock)
        {
            _sessions.Remove((userId, sessionId));
        }
        return Task.CompletedTask;
    }

    public Task RevokeAllSessionsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_lock)
        {
            var sessionsToRemove = _sessions.Keys.Where(x => x.UserId == userId).ToList();

            foreach (var sessionKey in sessionsToRemove)
            {
                _sessions.Remove(sessionKey);
            }
        }
        return Task.CompletedTask;
    }
}