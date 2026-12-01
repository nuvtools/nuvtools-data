using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.DependencyInjection;

namespace NuvTools.Data.EntityFrameworkCore.Sqlite.Extensions;

/// <summary>
/// Extension methods for registering SQLite DbContext instances in the dependency injection container.
/// </summary>
public static class ServiceCollectionExtensions
{

    /// <summary>
    /// Loads configuration from a JSON settings file.
    /// </summary>
    /// <param name="settingsFileName">The name of the settings file.</param>
    /// <returns>The loaded configuration.</returns>
    private static IConfiguration GetConfiguration(string settingsFileName)
    {
        var builder = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory());

        var path = new JsonConfigurationSource { Path = settingsFileName };

        builder.AddJsonFile((a) =>
            {
                a.Path = path.Path;
                a.Optional = path.Optional;
                a.ReloadOnChange = path.ReloadOnChange;
                a.ReloadDelay = path.ReloadDelay;
            });

        return builder.Build();
    }

    /// <summary>
    /// Registers a SQLite DbContext in the service collection using a connection name from a settings file.
    /// </summary>
    /// <typeparam name="TContext">The type of DbContext to register.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="connectionName">The name of the connection string in the settings file.</param>
    /// <param name="settingsFileName">The settings file name. Defaults to "appsettings.json".</param>
    /// <param name="sqliteOptionsAction">Optional action to configure SQLite-specific options.</param>
    /// <param name="contextLifetime">The lifetime of the DbContext in the DI container. Defaults to Scoped.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddDatabaseByConnectionName<TContext>(
        this IServiceCollection services,
        string connectionName,
        string settingsFileName = "appsettings.json",
        Action<SqliteDbContextOptionsBuilder>? sqliteOptionsAction = null,
        ServiceLifetime contextLifetime = ServiceLifetime.Scoped) where TContext : DbContext
    {
        IConfiguration configuration = GetConfiguration(settingsFileName);
        return services.AddDatabaseByConnectionName<TContext>(configuration, connectionName, sqliteOptionsAction, contextLifetime);
    }

    /// <summary>
    /// Registers a SQLite DbContext in the service collection using a connection name from an existing configuration.
    /// </summary>
    /// <typeparam name="TContext">The type of DbContext to register.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The configuration containing connection strings.</param>
    /// <param name="connectionName">The name of the connection string in the configuration.</param>
    /// <param name="sqliteOptionsAction">Optional action to configure SQLite-specific options.</param>
    /// <param name="contextLifetime">The lifetime of the DbContext in the DI container. Defaults to Scoped.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddDatabaseByConnectionName<TContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        string connectionName,
        Action<SqliteDbContextOptionsBuilder>? sqliteOptionsAction = null,
        ServiceLifetime contextLifetime = ServiceLifetime.Scoped) where TContext : DbContext
    {
        return services.AddDatabase<TContext>(configuration.GetConnectionString(connectionName), sqliteOptionsAction, contextLifetime);
    }

    /// <summary>
    /// Registers a SQLite DbContext in the service collection using a connection string.
    /// </summary>
    /// <typeparam name="TContext">The type of DbContext to register.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="connectionString">The SQLite connection string.</param>
    /// <param name="sqliteOptionsAction">Optional action to configure SQLite-specific options.</param>
    /// <param name="contextLifetime">The lifetime of the DbContext in the DI container. Defaults to Scoped.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddDatabase<TContext>(
        this IServiceCollection services,
        string? connectionString,
        Action<SqliteDbContextOptionsBuilder>? sqliteOptionsAction = null,
        ServiceLifetime contextLifetime = ServiceLifetime.Scoped) where TContext : DbContext
    {
        // No IDbContextTransactionLock is registered: SQLite allows a single writer per database file, so
        // a write transaction already serializes its callers, and DbContextBase.AcquireTransactionLockAsync
        // does nothing when no implementation is found.

        return services
            .AddDbContext<TContext>(options => options
                .UseSqlite(connectionString, sqliteOptionsAction), contextLifetime: contextLifetime);
    }
}