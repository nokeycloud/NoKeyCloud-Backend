using Moq;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Application.Features.Vault.GetMasterKeyWraps;
using noKeyCloud.Contracts.Vault;
using noKeyCloud.Domain.Entities;
using noKeyCloud.Domain.Enums;
using noKeyCloud.Domain.ValueObjects;

namespace noKeyCloud.Application.UnitTests.Features.Vault.GetMasterKeyWraps;

public class GetMasterKeyWrapsHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly Mock<IMasterKeyWrapRepository> _repositoryMock;
    private readonly GetMasterKeyWrapsHandler _handler;

    public GetMasterKeyWrapsHandlerTests()
    {
        _repositoryMock = new Mock<IMasterKeyWrapRepository>();
        _handler = new GetMasterKeyWrapsHandler(_repositoryMock.Object);
    }

    [Fact]
    public async Task Handle_WhenUserHasMultipleWraps_ShouldReturnAllMapped()
    {
        var userId = Guid.NewGuid();
        var saltA = Enumerable.Repeat((byte)3, Argon2idParams.SaltLength).ToArray();
        var saltB = Enumerable.Repeat((byte)7, Argon2idParams.SaltLength).ToArray();
        var saltC = Enumerable.Repeat((byte)11, Argon2idParams.SaltLength).ToArray();

        var opaqueWrap = new MasterKeyWrap(
            Guid.NewGuid(), userId, MasterKeyWrapType.OpaquePassword, [1, 2], saltA, Argon2idParams.Default);
        var passphraseWrap = new MasterKeyWrap(
            Guid.NewGuid(), userId, MasterKeyWrapType.Passphrase, [5, 6], saltB, new Argon2idParams(32_768, 4, 1));
        var webAuthnWrap = new MasterKeyWrap(
            Guid.NewGuid(), userId, MasterKeyWrapType.WebAuthn, [9, 10], saltC,
            argon2idParams: null, webAuthnCredentialId: Guid.NewGuid());

        _repositoryMock
            .Setup(r => r.GetAllByUserIdAsync(userId, Ct))
            .ReturnsAsync([opaqueWrap, passphraseWrap, webAuthnWrap]);

        var result = await _handler.Handle(new GetMasterKeyWrapsQuery(userId), Ct);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(3, result.Value.Wraps.Count);

        Assert.Equal(opaqueWrap.Id, result.Value.Wraps[0].Id);
        Assert.Equal(MasterKeyWrapTypeDto.OpaquePassword, result.Value.Wraps[0].Type);
        Assert.NotNull(result.Value.Wraps[0].Argon2idParams);

        Assert.Equal(passphraseWrap.Id, result.Value.Wraps[1].Id);
        Assert.Equal(MasterKeyWrapTypeDto.Passphrase, result.Value.Wraps[1].Type);
        Assert.Equal(32_768, result.Value.Wraps[1].Argon2idParams!.MemorySizeKiB);

        Assert.Equal(webAuthnWrap.Id, result.Value.Wraps[2].Id);
        Assert.Equal(MasterKeyWrapTypeDto.WebAuthn, result.Value.Wraps[2].Type);
        Assert.Null(result.Value.Wraps[2].Argon2idParams);
    }

    [Fact]
    public async Task Handle_WhenUserHasNoWraps_ShouldReturnSuccessWithEmptyList()
    {
        var userId = Guid.NewGuid();
        _repositoryMock
            .Setup(r => r.GetAllByUserIdAsync(userId, Ct))
            .ReturnsAsync([]);

        var result = await _handler.Handle(new GetMasterKeyWrapsQuery(userId), Ct);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Empty(result.Value.Wraps);
    }
}