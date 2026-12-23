using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using noKeyCloud.Application.Abstractions.Repositories;
using noKeyCloud.Application.Abstractions.Services;
using noKeyCloud.Application.Configuration;
using noKeyCloud.Infrastructure.Options;
using noKeyCloud.Infrastructure.Repositories;
using noKeyCloud.Infrastructure.Security.Opaque;
using noKeyCloud.Infrastructure.Services;
using Npgsql;
using StackExchange.Redis;

namespace noKeyCloud.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Configures infrastructure layer services, including database context, repositories, and other infrastructure-specific services. Reads PostgreSQL connection details from the 'DB_HOST' environment variable and configures the DbContext accordingly.
    /// </summary>
    /// <param name="config">Builder configuration instance</param>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {

        // Register infrastructure services and repositories

        var cacheProvider = Environment.GetEnvironmentVariable("CACHE_PROVIDER");

        if (string.IsNullOrWhiteSpace(cacheProvider))
        {
            throw new InvalidOperationException("Required environment variable 'CACHE_PROVIDER' is missing.");
        }

        if (cacheProvider.Equals("Redis", StringComparison.OrdinalIgnoreCase))
        {
            var redisConnectionString = Environment.GetEnvironmentVariable("REDIS_HOST");

            if (string.IsNullOrWhiteSpace(redisConnectionString))
            {
                throw new InvalidOperationException("Required environment variable 'REDIS_HOST' is missing.");
            }

            try
            {
                var redis = ConnectionMultiplexer.Connect(redisConnectionString);

                services.AddSingleton<IConnectionMultiplexer>(redis);

                services.AddStackExchangeRedisCache(options =>
                {
                    options.Configuration = redisConnectionString;
                });

                services.AddScoped<IRefreshTokenProvider, RedisRefreshTokenProvider>();
            }
            catch (Exception e)
            {
                Console.WriteLine("WARNING: Redis connection failed. Switching to in-memory cache.");

                services.AddDistributedMemoryCache();

                services.AddSingleton<IRefreshTokenProvider, MemoryRefreshTokenProvider>();
            }
        }
        else if (cacheProvider.Equals("Memory", StringComparison.OrdinalIgnoreCase))
        {
            services.AddDistributedMemoryCache();

            services.AddSingleton<IRefreshTokenProvider, MemoryRefreshTokenProvider>();
        }
        else
        {
            throw new InvalidOperationException($"Unsupported CACHE_PROVIDER value: '{cacheProvider}'. Use 'Redis' or 'Memory'.");
        }

        services.AddScoped<IFolderRepository, FolderRepository>();
        
        services.AddScoped<IRecoveryMethodRepository, RecoveryMethodRepository>();

        services.AddScoped<IUserRepository, UserRepository>();

        services.AddScoped<IJwtProvider, JwtProvider>();

        services.AddScoped<IFileRepository, FileRepository>();

        services.AddScoped<IRegisterInviteRepository, RegisterInviteRepository>();
        
        services.AddScoped<IOpaqueAuthService, OpaqueAuthService>();
        
        services.AddSingleton<IOpaqueServerSetupProvider, OpaqueServerSetupProvider>();

        services.AddSingleton<IOpaqueSessionStore, OpaqueSessionStoreProvider>();
        
        services.Configure<JwtOptions>(config.GetSection(JwtOptions.SectionName));
        
        services.Configure<UploadCleanupOptions>(config.GetSection(UploadCleanupOptions.SectionName));
        
        services.AddSingleton<IUploadSessionStore, CacheUploadSessionStore>();
        
        services.AddHostedService<TempFileCleanupService>();
        
        services.AddScoped<IAuthService, AuthService>();
        
        services.AddScoped<IOpaqueCredentialRepository, OpaqueCredentialRepository>();
        
        services.AddScoped<IMasterKeyWrapRepository, MasterKeyWrapRepository>();
        
        services.AddScoped<IWebAuthnCredentialRepository, WebAuthnCredentialRepository>();
        
        services.AddScoped<IExternalLoginRepository, ExternalLoginRepository>();
        
        services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
        
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<DataContext>());


        var postgreUrl = Environment.GetEnvironmentVariable("DB_HOST");
        if (string.IsNullOrWhiteSpace(postgreUrl))
        {
            throw new InvalidOperationException("Required environment variable 'DB_HOST' is missing or empty. Configure 'DB_HOST' with the PostgreSQL connection URL before starting the application.");
        }


        var uri = new Uri(postgreUrl);
        var userInfo = uri.UserInfo.Split(':');
        var npgsqlBuilder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port,
            Database = uri.AbsolutePath.TrimStart('/'),
            Username = userInfo[0],
            Password = userInfo[1],
            Pooling = true,
        };

        try
        {
            using var connection = new NpgsqlConnection(npgsqlBuilder.ConnectionString);
            connection.Open();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Failed to connect to PostgreSQL using the provided DB_HOST connection URL.", ex);
        }

        services.AddDbContext<DataContext>(opts =>
            opts.UseNpgsql(
                npgsqlBuilder.ConnectionString,
                sqlOpts => sqlOpts.EnableRetryOnFailure()
            )
        );

        return services;
    }
}