using AutoMapper;

using Microsoft.EntityFrameworkCore;

using Microsoft.Extensions.Logging.Abstractions;

using Persistence;
using Persistence.Extensions;

using Queries.MapperProfiles;

using Testcontainers.MsSql;

using Xunit;

namespace Integration.Test;

/// <summary>
/// Starts a real SQL Server container once per test assembly and applies the
/// application's migrations, so the transaction flows run against the same
/// schema and constraints as production.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
        .WithDatabase("HaSpMan")
        .Build();

    private string _connectionString = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        _connectionString = _container.GetConnectionString();
        DbContextExtensions.MigrateHaSpManContext(_connectionString);
    }

    public HaSpManContext CreateContext()
        => new(new DbContextOptionsBuilder<HaSpManContext>()
            .UseSqlServer(_connectionString, b => b.MigrationsAssembly("Persistence"))
            .Options);

    public static IMapper CreateMapper()
    {
        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<TransactionProfile>();
        }, NullLoggerFactory.Instance);

        return new Mapper(config);
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();
}

[CollectionDefinition(nameof(SqlServerCollection))]
public sealed class SqlServerCollection : ICollectionFixture<SqlServerFixture>;
