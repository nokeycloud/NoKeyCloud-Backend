using Moq;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Application.Features.Vault.CreateMasterKeyWrap;
using noKeyCloud.Contracts.Vault;
using noKeyCloud.Domain.Entities;
using noKeyCloud.Domain.Enums;
using noKeyCloud.Domain.ValueObjects;

namespace noKeyCloud.Application.UnitTests.Features.Vault.CreateMasterKeyWrap;

public class CreateMasterKeyWrapHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private const string InvalidWrapMessage = "Invalid master key wrap parameters.";

    private static readonly byte[] ValidEncryptedKey = [1, 2, 3, 4];
    private static readonly byte[] ValidSalt = Enumerable
        .Range(1, Argon2idParams.SaltLength)
        .Select(i => (byte)i)
        .ToArray();
    private static readonly Argon2idParamsDto ValidKdf = new(65_536, 3, 1);

    private readonly Mock<IMasterKeyWrapRepository> _repositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly CreateMasterKeyWrapHandler _handler;

    public CreateMasterKeyWrapHandlerTests()
    {
        _repositoryMock = new Mock<IMasterKeyWrapRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new CreateMasterKeyWrapHandler(_repositoryMock.Object, _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task Handle_ValidPassphraseWrap_ShouldPersistAndReturnId()
    {
        var userId = Guid.NewGuid();
        MasterKeyWrap? captured = null;
        _repositoryMock
            .Setup(r => r.Add(It.IsAny<MasterKeyWrap>()))
            .Callback<MasterKeyWrap>(w => captured = w);

        var command = new CreateMasterKeyWrapCommand(
            userId, MasterKeyWrapTypeDto.Passphrase, ValidEncryptedKey, ValidSalt, ValidKdf, null);

        var result = await _handler.Handle(command, Ct);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.NotEqual(Guid.Empty, result.Value.Id);
        Assert.NotNull(captured);
        Assert.Equal(result.Value.Id, captured.Id);
        Assert.Equal(userId, captured.UserId);
        Assert.Equal(MasterKeyWrapType.Passphrase, captured.Type);
        Assert.Equal(ValidEncryptedKey, captured.WrappedMasterKey);
        Assert.Equal(ValidSalt, captured.Salt);
        Assert.NotNull(captured.Argon2idParams);
        Assert.Equal(65_536, captured.Argon2idParams.MemorySizeKiB);

        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(Ct), Times.Once);
    }

    [Fact]
    public async Task Handle_ValidWebAuthnWrap_ShouldPersistWithCredentialIdAndNullKdf()
    {
        var userId = Guid.NewGuid();
        var credentialId = Guid.NewGuid();
        MasterKeyWrap? captured = null;
        _repositoryMock
            .Setup(r => r.Add(It.IsAny<MasterKeyWrap>()))
            .Callback<MasterKeyWrap>(w => captured = w);

        var command = new CreateMasterKeyWrapCommand(
            userId, MasterKeyWrapTypeDto.WebAuthn, ValidEncryptedKey, ValidSalt, null, credentialId);

        var result = await _handler.Handle(command, Ct);

        Assert.True(result.IsSuccess);
        Assert.NotNull(captured);
        Assert.Equal(MasterKeyWrapType.WebAuthn, captured.Type);
        Assert.Equal(credentialId, captured.WebAuthnCredentialId);
        Assert.Null(captured.Argon2idParams);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(Ct), Times.Once);
    }

    [Fact]
    public async Task Handle_EmptyEncryptedMasterKey_ShouldReturnGenericFailureWithoutPersisting()
    {
        var command = new CreateMasterKeyWrapCommand(
            Guid.NewGuid(), MasterKeyWrapTypeDto.Passphrase, [], ValidSalt, ValidKdf, null);

        var result = await _handler.Handle(command, Ct);

        Assert.False(result.IsSuccess);
        Assert.Equal(InvalidWrapMessage, result.Error);
        _repositoryMock.Verify(r => r.Add(It.IsAny<MasterKeyWrap>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_EmptySalt_ShouldReturnGenericFailureWithoutPersisting()
    {
        var command = new CreateMasterKeyWrapCommand(
            Guid.NewGuid(), MasterKeyWrapTypeDto.Passphrase, ValidEncryptedKey, [], ValidKdf, null);

        var result = await _handler.Handle(command, Ct);

        Assert.False(result.IsSuccess);
        Assert.Equal(InvalidWrapMessage, result.Error);
        _repositoryMock.Verify(r => r.Add(It.IsAny<MasterKeyWrap>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ShortSalt_ShouldReturnGenericFailureWithoutPersisting()
    {
        var command = new CreateMasterKeyWrapCommand(
            Guid.NewGuid(), MasterKeyWrapTypeDto.Passphrase, ValidEncryptedKey, [1, 2, 3, 4], ValidKdf, null);

        var result = await _handler.Handle(command, Ct);

        Assert.False(result.IsSuccess);
        Assert.Equal(InvalidWrapMessage, result.Error);
        _repositoryMock.Verify(r => r.Add(It.IsAny<MasterKeyWrap>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_DuplicateOpaquePasswordWrap_ShouldReturnFailure()
    {
        var userId = Guid.NewGuid();
        var existing = new MasterKeyWrap(
            Guid.NewGuid(), userId, MasterKeyWrapType.OpaquePassword, ValidEncryptedKey, ValidSalt, Argon2idParams.Default);

        _repositoryMock
            .Setup(r => r.GetByUserIdAndTypeAsync(userId, MasterKeyWrapType.OpaquePassword, Ct))
            .ReturnsAsync(existing);

        var command = new CreateMasterKeyWrapCommand(
            userId, MasterKeyWrapTypeDto.OpaquePassword, ValidEncryptedKey, ValidSalt, ValidKdf, null);

        var result = await _handler.Handle(command, Ct);

        Assert.False(result.IsSuccess);
        Assert.Equal("An OpaquePassword wrap already exists for this user.", result.Error);
        _repositoryMock.Verify(r => r.Add(It.IsAny<MasterKeyWrap>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_PassphraseWithoutArgon2idParams_ShouldReturnGenericFailure()
    {
        var command = new CreateMasterKeyWrapCommand(
            Guid.NewGuid(), MasterKeyWrapTypeDto.Passphrase, ValidEncryptedKey, ValidSalt, null, null);

        var result = await _handler.Handle(command, Ct);

        Assert.False(result.IsSuccess);
        Assert.Equal(InvalidWrapMessage, result.Error);
        _repositoryMock.Verify(r => r.Add(It.IsAny<MasterKeyWrap>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WebAuthnWithoutCredentialId_ShouldReturnGenericFailure()
    {
        var command = new CreateMasterKeyWrapCommand(
            Guid.NewGuid(), MasterKeyWrapTypeDto.WebAuthn, ValidEncryptedKey, ValidSalt, null, null);

        var result = await _handler.Handle(command, Ct);

        Assert.False(result.IsSuccess);
        Assert.Equal(InvalidWrapMessage, result.Error);
        _repositoryMock.Verify(r => r.Add(It.IsAny<MasterKeyWrap>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_Argon2idParamsBelowMinimum_ShouldReturnGenericFailure()
    {
        var weakKdf = new Argon2idParamsDto(MemorySizeKiB: 1024, Iterations: 1, Parallelism: 1);
        var command = new CreateMasterKeyWrapCommand(
            Guid.NewGuid(), MasterKeyWrapTypeDto.Passphrase, ValidEncryptedKey, ValidSalt, weakKdf, null);

        var result = await _handler.Handle(command, Ct);

        Assert.False(result.IsSuccess);
        Assert.Equal(InvalidWrapMessage, result.Error);
        _repositoryMock.Verify(r => r.Add(It.IsAny<MasterKeyWrap>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_Argon2idMemoryBelowEightTimesParallelism_ShouldReturnGenericFailure()
    {
        var invalidKdf = new Argon2idParamsDto(MemorySizeKiB: 19_456, Iterations: 2, Parallelism: 3_000);
        var command = new CreateMasterKeyWrapCommand(
            Guid.NewGuid(), MasterKeyWrapTypeDto.Passphrase, ValidEncryptedKey, ValidSalt, invalidKdf, null);

        var result = await _handler.Handle(command, Ct);

        Assert.False(result.IsSuccess);
        Assert.Equal(InvalidWrapMessage, result.Error);
        _repositoryMock.Verify(r => r.Add(It.IsAny<MasterKeyWrap>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_Argon2idParamsAboveMaximum_ShouldReturnGenericFailure()
    {
        var invalidKdf = new Argon2idParamsDto(
            MemorySizeKiB: Argon2idParams.MaxMemorySizeKiB + 1,
            Iterations: 2,
            Parallelism: 1);
        var command = new CreateMasterKeyWrapCommand(
            Guid.NewGuid(), MasterKeyWrapTypeDto.Passphrase, ValidEncryptedKey, ValidSalt, invalidKdf, null);

        var result = await _handler.Handle(command, Ct);

        Assert.False(result.IsSuccess);
        Assert.Equal(InvalidWrapMessage, result.Error);
        _repositoryMock.Verify(r => r.Add(It.IsAny<MasterKeyWrap>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}