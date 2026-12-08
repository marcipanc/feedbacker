using feedbacker.Application;
using feedbacker.Infrastructure;

namespace feedbacker.Server.Reports;

public class UnsupportedFileFormatException(string filename)
    : Exception($"Unsupported file format: {Path.GetExtension(filename)}");

public class ReportIoFactory : IReportIoFactory
{
    public bool CanHandle(string fileName)
    {
        throw new NotImplementedException();
    }

    public IDataReader CreateReader(string fileName, Stream input)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();

        return extension switch
        {
            ".xlsx" => new XlsxDataReader(input),
            _ => throw new UnsupportedFileFormatException(fileName),
        };    
    }

    public IDataExporter CreateExporter(string fileName, Stream output)
    {
        throw new NotImplementedException();
    }
}