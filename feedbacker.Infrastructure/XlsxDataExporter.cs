using feedbacker.Application;
using feedbacker.Domain;

namespace feedbacker.Infrastructure;

public class XlsxDataExporter(Stream stream) : IDataExporter
{
    public Task ExportAsync(StatisticResult calculatedData, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }
}