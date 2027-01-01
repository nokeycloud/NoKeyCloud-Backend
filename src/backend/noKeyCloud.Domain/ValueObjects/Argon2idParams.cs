namespace noKeyCloud.Domain.ValueObjects;

public sealed record Argon2idParams
{
    private const int MinMemorySizeKiB = 19_456;
    public const int MaxMemorySizeKiB = 262_144;
    private const int MinIterations = 2;
    public const int MaxIterations = 10;
    private const int MinParallelism = 1;
    public const int MaxParallelism = 16;
    public const int SaltLength = 16;

    public int MemorySizeKiB { get; private set; }
    public int Iterations { get; private set; }
    public int Parallelism { get; private set; }

    public Argon2idParams(int memorySizeKiB, int iterations, int parallelism)
    {
        if (memorySizeKiB < MinMemorySizeKiB || memorySizeKiB > MaxMemorySizeKiB)
            throw new ArgumentOutOfRangeException(
                nameof(memorySizeKiB),
                $"Memory must be between {MinMemorySizeKiB} and {MaxMemorySizeKiB} KiB.");
        if (iterations < MinIterations || iterations > MaxIterations)
            throw new ArgumentOutOfRangeException(
                nameof(iterations),
                $"Iterations must be between {MinIterations} and {MaxIterations}.");
        if (parallelism < MinParallelism || parallelism > MaxParallelism)
            throw new ArgumentOutOfRangeException(
                nameof(parallelism),
                $"Parallelism must be between {MinParallelism} and {MaxParallelism}.");

        MemorySizeKiB = memorySizeKiB;
        Iterations = iterations;
        Parallelism = parallelism;
    }

    public static void ValidateSalt(byte[] salt, string paramName)
    {
        if (salt is null)
            throw new ArgumentNullException(paramName);
        if (salt.Length != SaltLength)
            throw new ArgumentException($"Salt must be exactly {SaltLength} bytes.", paramName);
    }

    public static Argon2idParams Default => new(memorySizeKiB: 65_536, iterations: 3, parallelism: 1);

    private Argon2idParams() { }
}