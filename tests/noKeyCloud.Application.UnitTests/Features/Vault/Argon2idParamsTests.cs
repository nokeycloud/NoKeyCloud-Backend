using noKeyCloud.Domain.ValueObjects;

namespace noKeyCloud.Application.UnitTests.Features.Vault;

public class Argon2idParamsTests
{
    [Fact]
    public void Constructor_Default_ShouldBeValid()
    {
        var parameters = Argon2idParams.Default;

        Assert.Equal(65_536, parameters.MemorySizeKiB);
        Assert.Equal(3, parameters.Iterations);
        Assert.Equal(1, parameters.Parallelism);
    }

    [Fact]
    public void Constructor_MemoryBelowMinimum_ShouldThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Argon2idParams(19_455, 2, 1));
    }

    [Fact]
    public void Constructor_MemoryAboveMaximum_ShouldThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Argon2idParams(Argon2idParams.MaxMemorySizeKiB + 1, 2, 1));
    }

    [Fact]
    public void Constructor_IterationsOutOfRange_ShouldThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Argon2idParams(19_456, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Argon2idParams(19_456, Argon2idParams.MaxIterations + 1, 1));
    }

    [Fact]
    public void Constructor_ParallelismOutOfRange_ShouldThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Argon2idParams(19_456, 2, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Argon2idParams(19_456, 2, Argon2idParams.MaxParallelism + 1));
    }

    [Fact]
    public void Constructor_MemoryBelowEightTimesParallelism_ShouldThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Argon2idParams(19_456, 2, 3_000));
    }

    [Fact]
    public void ValidateSalt_ValidSalt_ShouldPass()
    {
        Argon2idParams.ValidateSalt(new byte[Argon2idParams.SaltLength], "salt");
    }

    [Fact]
    public void ValidateSalt_InvalidSaltLength_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() =>
            Argon2idParams.ValidateSalt(new byte[Argon2idParams.SaltLength - 1], "salt"));
        Assert.Throws<ArgumentException>(() =>
            Argon2idParams.ValidateSalt(new byte[Argon2idParams.SaltLength + 1], "salt"));
    }
}