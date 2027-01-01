namespace noKeyCloud.Contracts.Vault;

public record Argon2idParamsDto(
    int MemorySizeKiB,
    int Iterations,
    int Parallelism);