using feedbacker.Application;

namespace feedbacker.Infrastructure;

public class XlsxDataReader(Stream stream) : IDataReader
{
    public Task<IStatisticsData> ReadAsync(CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }
}