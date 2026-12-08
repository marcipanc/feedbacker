using feedbacker.Application;

namespace feedbacker.Server.Reports;

public interface IReportIoFactory
{
    IDataReader CreateReader(string fileName, Stream input);
    IDataExporter CreateExporter(string fileName, Stream output);
}