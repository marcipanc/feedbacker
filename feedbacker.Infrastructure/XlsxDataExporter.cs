using feedbacker.Application;

namespace feedbacker.Infrastructure;

public class XlsxDataExporter(Stream stream) : IDataExporter
{
    public Task ExportAsync(IStatisticsResult calculatedData, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }
}