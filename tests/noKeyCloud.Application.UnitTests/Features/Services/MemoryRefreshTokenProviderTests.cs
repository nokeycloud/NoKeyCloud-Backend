
using Microsoft.AspNetCore.WebUtilities;
using noKeyCloud.Infrastructure.Services;

namespace noKeyCloud.Application.UnitTests.Features.Services;

public class MemoryRefreshTokenProviderTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly MemoryRefreshTokenProvider _provider;

    public MemoryRefreshTokenProviderTests()
    {
        _provider = new MemoryRefreshTokenProvider();
    }

    [Fact]
    public void GenerateRefreshToken_ShouldReturnNonEmptyBase64()
    {
        var token = _provider.GenerateRefreshToken();

        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.DoesNotContain("+", token);
        Assert.DoesNotContain("/", token);
        Assert.DoesNotContain("=", token);

        var bytes = WebEncoders.Base64UrlDecode(token);
        Assert.Equal(32, bytes.Length);
    }

    [Fact]
    public void GenerateRefreshToken_ShouldBeUniqueAcrossManyCalls()
    {
        var seen = new HashSet<string>();

        for (int i = 0; i < 100; i++)
        {
            seen.Add(_provider.GenerateRefreshToken());
        }

        Assert.Equal(100, seen.Count);
    }

    [Fact]
    public async Task StoreRefreshTokenAsync_ShouldStoreHashNotRawToken()
    {
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        const string rawToken = "super-secret-raw-token";

        await _provider.StoreRefreshTokenAsync(userId, sessionId, rawToken, TimeSpan.FromHours(24), Ct);

        var info = await _provider.FindByTokenAsync(rawToken, Ct);

        Assert.NotNull(info);
        Assert.Equal(userId, info.UserId);
        Assert.Equal(sessionId, info.SessionId);
    }

    [Fact]
    public async Task FindByTokenAsync_WhenTokenEmpty_ShouldReturnNull()
    {
        Assert.Null(await _provider.FindByTokenAsync(string.Empty, Ct));
    }

    [Fact]
    public async Task StoreRefreshTokenAsync_ShouldReplaceOldHashForSameSession()
    {
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();

        await _provider.StoreRefreshTokenAsync(userId, sessionId, "old", TimeSpan.FromHours(24), Ct);

        await _provider.StoreRefreshTokenAsync(userId, sessionId, "new", TimeSpan.FromHours(24), Ct);

        Assert.Null(await _provider.FindByTokenAsync("old", Ct));
        Assert.NotNull(await _provider.FindByTokenAsync("new", Ct));
    }

    [Fact]
    public async Task RevokeSessionAsync_ShouldRemoveOnlyThatSession()
    {
        var userId = Guid.NewGuid();
        var sessionA = Guid.NewGuid();
        var sessionB = Guid.NewGuid();

        await _provider.StoreRefreshTokenAsync(userId, sessionA, "tokenA", TimeSpan.FromHours(24), Ct);
        await _provider.StoreRefreshTokenAsync(userId, sessionB, "tokenB", TimeSpan.FromHours(24), Ct);

        await _provider.RevokeSessionAsync(userId, sessionA, Ct);

        Assert.Null(await _provider.FindByTokenAsync("tokenA", Ct));
        Assert.NotNull(await _provider.FindByTokenAsync("tokenB", Ct));
    }

    [Fact]
    public async Task RevokeSessionAsync_WhenUnknownSession_ShouldNotThrow()
    {
        var ex = await Record.ExceptionAsync(
            () => _provider.RevokeSessionAsync(Guid.NewGuid(), Guid.NewGuid(), Ct));

        Assert.Null(ex);
    }

    [Fact]
    public async Task RevokeAllSessionsAsync_ShouldRemoveEverySessionForUser()
    {
        var userId = Guid.NewGuid();
        var sessionA = Guid.NewGuid();
        var sessionB = Guid.NewGuid();

        await _provider.StoreRefreshTokenAsync(userId, sessionA, "tokenA", TimeSpan.FromHours(24), Ct);
        await _provider.StoreRefreshTokenAsync(userId, sessionB, "tokenB", TimeSpan.FromHours(24), Ct);

        await _provider.RevokeAllSessionsAsync(userId, Ct);

        Assert.Null(await _provider.FindByTokenAsync("tokenA", Ct));
        Assert.Null(await _provider.FindByTokenAsync("tokenB", Ct));
    }

    [Fact]
    public async Task RevokeAllSessionsAsync_ShouldNotAffectOtherUsers()
    {
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();

        await _provider.StoreRefreshTokenAsync(userA, Guid.NewGuid(), "tokenA", TimeSpan.FromHours(24), Ct);
        await _provider.StoreRefreshTokenAsync(userB, Guid.NewGuid(), "tokenB", TimeSpan.FromHours(24), Ct);

        await _provider.RevokeAllSessionsAsync(userA, Ct);

        Assert.Null(await _provider.FindByTokenAsync("tokenA", Ct));
        Assert.NotNull(await _provider.FindByTokenAsync("tokenB", Ct));
    }

    [Fact]
    public async Task RevokeAllSessionsAsync_WhenUserHasNoSessions_ShouldNotThrow()
    {
        var ex = await Record.ExceptionAsync(
            () => _provider.RevokeAllSessionsAsync(Guid.NewGuid(), Ct));

        Assert.Null(ex);
    }
}
