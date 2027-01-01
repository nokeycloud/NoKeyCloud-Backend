using Moq;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Application.Features.Vault.GetMasterKeyWrap;
using noKeyCloud.Contracts.Vault;
using noKeyCloud.Domain.Entities;
using noKeyCloud.Domain.Enums;
using noKeyCloud.Domain.ValueObjects;

namespace noKeyCloud.Application.UnitTests.Features.Vault.GetMasterKeyWrap;

public class GetMasterKeyWrapHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly Mock<IMasterKeyWrapRepository> _repositoryMock;
    private readonly GetMasterKeyWrapHandler _handler;

    public GetMasterKeyWrapHandlerTests()
    {
        _repositoryMock = new Mock<IMasterKeyWrapRepository>();
        _handler = new GetMasterKeyWrapHandler(_repositoryMock.Object);
    }

    [Fact]
    public async Task Handle_WhenOpaquePasswordWrapExists_ShouldReturnMappedResponse()
    {
        var userId = Guid.NewGuid();
        var wrapId = Guid.NewGuid();
        var encryptedKey = new byte[] { 1, 2, 3 };
        var salt = Enumerable.Repeat((byte)4, Argon2idParams.SaltLength).ToArray();
        var kdf = new Argon2idParams(65_536, 3, 2);

        var wrap = new MasterKeyWrap(wrapId, userId, MasterKeyWrapType.OpaquePassword, encryptedKey, salt, kdf);

        _repositoryMock
            .Setup(r => r.GetByUserIdAndTypeAsync(userId, MasterKeyWrapType.OpaquePassword, Ct))
            .ReturnsAsync(wrap);

        var result = await _handler.Handle(
            new GetMasterKeyWrapQuery(userId, MasterKeyWrapTypeDto.OpaquePassword), Ct);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(wrapId, result.Value.Id);
        Assert.Equal(MasterKeyWrapTypeDto.OpaquePassword, result.Value.Type);
        Assert.Equal(encryptedKey, result.Value.EncryptedMasterKey);
        Assert.Equal(salt, result.Value.KeySalt);
        Assert.NotNull(result.Value.Argon2idParams);
        Assert.Equal(65_536, result.Value.Argon2idParams.MemorySizeKiB);
        Assert.Equal(3, result.Value.Argon2idParams.Iterations);
        Assert.Equal(2, result.Value.Argon2idParams.Parallelism);
    }

    [Fact]
    public async Task Handle_WhenWebAuthnWrapExists_ShouldReturnNullArgon2idParams()
    {
        var userId = Guid.NewGuid();
        var wrapId = Guid.NewGuid();
        var credentialId = Guid.NewGuid();
        var encryptedKey = new byte[] { 10, 20 };
        var salt = Enumerable.Repeat((byte)30, Argon2idParams.SaltLength).ToArray();

        var wrap = new MasterKeyWrap(
            wrapId, userId, MasterKeyWrapType.WebAuthn, encryptedKey, salt,
            argon2idParams: null, webAuthnCredentialId: credentialId);

        _repositoryMock
            .Setup(r => r.GetByUserIdAndTypeAsync(userId, MasterKeyWrapType.WebAuthn, Ct))
            .ReturnsAsync(wrap);

        var result = await _handler.Handle(
            new GetMasterKeyWrapQuery(userId, MasterKeyWrapTypeDto.WebAuthn), Ct);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(MasterKeyWrapTypeDto.WebAuthn, result.Value.Type);
        Assert.Null(result.Value.Argon2idParams);
    }

    [Fact]
    public async Task Handle_WhenWrapNotFound_ShouldReturnFailure()
    {
        var userId = Guid.NewGuid();
        _repositoryMock
            .Setup(r => r.GetByUserIdAndTypeAsync(userId, MasterKeyWrapType.Passphrase, Ct))
            .ReturnsAsync((MasterKeyWrap?)null);

        var result = await _handler.Handle(
            new GetMasterKeyWrapQuery(userId, MasterKeyWrapTypeDto.Passphrase), Ct);

        Assert.False(result.IsSuccess);
        Assert.Equal("Master key wrap not found.", result.Error);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task Handle_WhenUnsupportedWrapTypeDto_ShouldThrowArgumentOutOfRangeException()
    {
        var query = new GetMasterKeyWrapQuery(Guid.NewGuid(), (MasterKeyWrapTypeDto)999);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _handler.Handle(query, Ct));
        _repositoryMock.Verify(
            r => r.GetByUserIdAndTypeAsync(It.IsAny<Guid>(), It.IsAny<MasterKeyWrapType>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}