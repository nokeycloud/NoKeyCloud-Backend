
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;
using Moq;
using noKeyCloud.Application.Configuration;
using noKeyCloud.Infrastructure.Services;

namespace noKeyCloud.Application.UnitTests.Features.Services;

public class JwtProviderTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private const int MaxLifetimeMinutes = 15;

    private readonly Mock<IDistributedCache> _cacheMock;
    private readonly JwtProvider _service;

    public JwtProviderTests()
    {
        _cacheMock = new Mock<IDistributedCache>();

        _cacheMock
            .Setup(m => m.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((byte[]?)null);

        _service = CreateSut(accessTokenLifetimeMinutes: MaxLifetimeMinutes);
    }

    private JwtProvider CreateSut(
        string? secretKey = null,
        int accessTokenLifetimeMinutes = MaxLifetimeMinutes)
    {
        return new JwtProvider(
            _cacheMock.Object,
            Options.Create(CreateJwtOptions(secretKey, accessTokenLifetimeMinutes)));
    }

    private static JwtOptions CreateJwtOptions(
        string? secretKey = null,
        int accessTokenLifetimeMinutes = MaxLifetimeMinutes)
    {
        return new JwtOptions
        {
            SecretKey = secretKey ?? "A_VERY_SECRET_KEY_THAT_IS_LONG_ENOUGH_FOR_HMACSHA256",
            ValidIssuer = ["noKeyCloud.api"],
            ValidAudience = ["noKeyCloud.api"],
            AccessTokenLifetimeMinutes = accessTokenLifetimeMinutes,
            RefreshTokenLifetimeHours = 24
        };
    }

    [Fact]
    public async Task JwtTokenService_ThrowsException_WhenSecretKeyMissing()
    {
        var jwtService = CreateSut(secretKey: string.Empty);
        var id = Guid.NewGuid();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => jwtService.JwtTokenService(id, false, Guid.NewGuid()));

        Assert.Equal("Missing JWT SecretKey environment variable", exception.Message);
    }

    [Fact]
    public async Task JwtTokenService_ReturnsValidToken_WhenConfiguredCorrectly()
    {
        var jwtService = CreateSut(accessTokenLifetimeMinutes: 60);
        var id = Guid.NewGuid();
        var sessionId = Guid.NewGuid();

        var tokenString = await jwtService.JwtTokenService(id, true, sessionId);

        Assert.False(string.IsNullOrEmpty(tokenString));

        var token = new JwtSecurityTokenHandler().ReadJwtToken(tokenString);

        Assert.Equal(id.ToString(), token.Subject);
        Assert.Contains(token.Claims, c => c.Type == JwtRegisteredClaimNames.Jti);
        Assert.Contains(token.Claims, c => c.Type == ClaimTypes.Role && c.Value == "admin");
        Assert.Contains(token.Claims, c => c.Type == JwtProvider.SessionIdClaimType && c.Value == sessionId.ToString());
    }

    [Fact]
    public async Task JwtTokenService_NonAdmin_DoesNotIncludeAdminRoleClaim()
    {
        var jwtService = CreateSut();
        var sessionId = Guid.NewGuid();

        var token = new JwtSecurityTokenHandler().ReadJwtToken(
            await jwtService.JwtTokenService(Guid.NewGuid(), false, sessionId));

        Assert.DoesNotContain(token.Claims, c => c.Type == ClaimTypes.Role && c.Value == "admin");
        Assert.Contains(token.Claims, c => c.Type == JwtProvider.SessionIdClaimType && c.Value == sessionId.ToString());
    }

    [Fact]
    public async Task JwtTokenService_WhenAccessTokenLifetimeMinutesIsSet_ExpClaimReflectsIt()
    {
        const int lifetimeMinutes = 42;
        var jwtService = CreateSut(accessTokenLifetimeMinutes: lifetimeMinutes);
        var before = DateTime.UtcNow;

        var tokenString = await jwtService.JwtTokenService(Guid.NewGuid(), false, Guid.NewGuid());

        var token = new JwtSecurityTokenHandler().ReadJwtToken(tokenString);
        var expectedExpiry = before.AddMinutes(lifetimeMinutes);

        var diff = (token.ValidTo - expectedExpiry).Duration();
        Assert.True(diff < TimeSpan.FromSeconds(30),
            $"Expected exp ~{expectedExpiry:O} but got {token.ValidTo:O} (diff {diff.TotalSeconds:F1}s)");
    }

    [Fact]
    public async Task JwtTokenService_WhenAccessTokenLifetimeMinutesDiffers_ExpClaimDiffers()
    {
        var jwtService15 = CreateSut(accessTokenLifetimeMinutes: 15);
        var jwtService42 = CreateSut(accessTokenLifetimeMinutes: 42);

        var token15 = new JwtSecurityTokenHandler().ReadJwtToken(
            await jwtService15.JwtTokenService(Guid.NewGuid(), false, Guid.NewGuid()));
        var token42 = new JwtSecurityTokenHandler().ReadJwtToken(
            await jwtService42.JwtTokenService(Guid.NewGuid(), false, Guid.NewGuid()));

        var delta = (token42.ValidTo - token15.ValidTo).TotalMinutes;
        Assert.InRange(delta, 26.0, 28.0);
    }

    [Fact]
    public async Task RevokeAsync_StoresKeyWithExpectedTtl()
    {
        DistributedCacheEntryOptions? capturedOptions = null;

        _cacheMock
            .Setup(d => d.SetAsync(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<DistributedCacheEntryOptions>(), It.IsAny<CancellationToken>()))
            .Callback<string, byte[], DistributedCacheEntryOptions, CancellationToken>((_, _, options, _) => capturedOptions = options)
            .Returns(Task.CompletedTask);

        await _service.RevokeAsync("abc123", TimeSpan.FromMinutes(5), Ct);

        Assert.NotNull(capturedOptions);
        Assert.Equal(TimeSpan.FromMinutes(5), capturedOptions.AbsoluteExpirationRelativeToNow);
    }

    [Fact]
    public async Task RevokeAsync_UsesExpectedCacheKey()
    {
        string? capturedKey = null;

        _cacheMock
            .Setup(d => d.SetAsync(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<DistributedCacheEntryOptions>(), It.IsAny<CancellationToken>()))
            .Callback<string, byte[], DistributedCacheEntryOptions, CancellationToken>((key, _, _, _) => capturedKey = key)
            .Returns(Task.CompletedTask);

        await _service.RevokeAsync("abc123", TimeSpan.FromMinutes(5), Ct);

        Assert.Equal("jwt-denylist:abc123", capturedKey);
    }

    [Fact]
    public async Task RevokeAsync_CapsTtlAtConfiguredMaxLifetime()
    {
        DistributedCacheEntryOptions? capturedOptions = null;

        _cacheMock
            .Setup(d => d.SetAsync(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<DistributedCacheEntryOptions>(), It.IsAny<CancellationToken>()))
            .Callback<string, byte[], DistributedCacheEntryOptions, CancellationToken>((_, _, options, _) => capturedOptions = options)
            .Returns(Task.CompletedTask);

        await _service.RevokeAsync("abc", TimeSpan.FromHours(10), Ct);

        Assert.NotNull(capturedOptions);
        Assert.Equal(TimeSpan.FromMinutes(MaxLifetimeMinutes), capturedOptions.AbsoluteExpirationRelativeToNow);
    }

    [Fact]
    public async Task RevokeAsync_WithZeroTtl_DoesNotWrite()
    {
        await _service.RevokeAsync("abc", TimeSpan.Zero, Ct);

        VerifyNoSetCalls();
    }

    [Fact]
    public async Task RevokeAsync_WithNegativeTtl_DoesNotWrite()
    {
        await _service.RevokeAsync("abc", TimeSpan.FromMinutes(-1), Ct);
        VerifyNoSetCalls();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task RevokeAsync_WithNullOrWhitespaceJti_DoesNotWrite(string? jti)
    {
        await _service.RevokeAsync(jti!, TimeSpan.FromMinutes(5), Ct);
        VerifyNoSetCalls();
    }

    [Fact]
    public async Task IsRevokedAsync_WhenKeyExists_ReturnsTrue()
    {
        _cacheMock
            .Setup(d => d.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([1]);

        var result = await _service.IsRevokedAsync("abc", Ct);

        Assert.True(result);
    }

    [Fact]
    public async Task IsRevokedAsync_WhenKeyMissing_ReturnsFalse()
    {
        _cacheMock
            .Setup(d => d.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((byte[]?)null);

        var result = await _service.IsRevokedAsync("abc", Ct);

        Assert.False(result);
    }

    [Fact]
    public async Task IsRevokedAsync_QueriesExpectedCacheKey()
    {
        string? capturedKey = null;

        _cacheMock
            .Setup(d => d.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, CancellationToken>((key, _) => capturedKey = key)
            .ReturnsAsync((byte[]?)null);

        await _service.IsRevokedAsync("abc123", Ct);

        Assert.Equal("jwt-denylist:abc123", capturedKey);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task IsRevokedAsync_WithNullOrWhitespaceJti_ReturnsFalse(string? jti)
    {
        var result = await _service.IsRevokedAsync(jti!, Ct);

        Assert.False(result);

        _cacheMock.Verify(d => d.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private void VerifyNoSetCalls()
    {
        _cacheMock.Verify(d => d.SetAsync(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<DistributedCacheEntryOptions>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}