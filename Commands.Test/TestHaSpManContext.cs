using Microsoft.EntityFrameworkCore;

using Persistence;

namespace Commands.Test;

/// <summary>
/// HaSpManContext.OnConfiguring always registers the SQL Server provider, which
/// conflicts with the InMemory provider used in tests. This subclass skips that
/// registration so the InMemory provider can be used.
/// </summary>
public class TestHaSpManContext : HaSpManContext
{
    public TestHaSpManContext(DbContextOptions<HaSpManContext> options)
        : base(options)
    {
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
    }

    public static TestHaSpManContext Create(string? databaseName = null) =>
        new(new DbContextOptionsBuilder<HaSpManContext>()
            .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString())
            .Options);
}
