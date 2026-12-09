using LiteDB;
using Microsoft.Extensions.Options;

namespace feedbacker.Infrastructure.Repository;

public interface ILiteDbContext
{
    public LiteDatabase Database { get; }
}
    
public class LiteDbContext : ILiteDbContext, IDisposable
{
    public LiteDatabase Database { get; }

    public LiteDbContext(IOptions<LiteDbOptions> options)
    {
        var dbPath = options.Value.DatabaseLocation;

        var directory = Path.GetDirectoryName(Path.GetFullPath(dbPath));
        if (!string.IsNullOrWhiteSpace(directory))
            Directory.CreateDirectory(directory);

        Database = new LiteDatabase(dbPath);
    }

    public void Dispose()
        => Database.Dispose();
}