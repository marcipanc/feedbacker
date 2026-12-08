using feedbacker.Application;

namespace feedbacker.Server.Reports;

public interface IReportIoFactory
{
    bool CanHandle(string fileName);
    IDataReader CreateReader(string fileName, Stream input);
    IDataExporter CreateExporter(string fileName, Stream output);
}