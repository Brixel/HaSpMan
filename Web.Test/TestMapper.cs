using AutoMapper;

using Microsoft.Extensions.Logging.Abstractions;

using Web.MapperProfiles;

namespace Web.Test;

public static class TestMapper
{
    public static IMapper Create()
    {
        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<MemberProfile>();
            cfg.AddProfile<TransactionProfile>();
            cfg.AddProfile<BankAccountProfile>();
        }, NullLoggerFactory.Instance);

        return new Mapper(config);
    }
}
