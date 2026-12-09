using LiteDB;
using Microsoft.Extensions.Options;

namespace feedbacker.Infrastructure.Repository;

public interface ILiteDbContext
{
    public LiteDatabase Database { get; }
}
    
public class LiteDbContext : ILiteDbContext
{
    public LiteDatabase Database { get; }

    public LiteDbContext(IOptions<LiteDbOptions> options)
    {
        Database = new LiteDatabase(options.Value.DatabaseLocation);
    }
}