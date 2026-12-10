using AutoMapper;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using Persistence;

using Queries.MapperProfiles;

namespace Queries.Test;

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

    public static TestHaSpManContext Create() =>
        new(new DbContextOptionsBuilder<HaSpManContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    public static IMapper CreateMapper()
    {
        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<MemberProfile>();
            cfg.AddProfile<TransactionProfile>();
        }, NullLoggerFactory.Instance);

        return new Mapper(config);
    }
}
