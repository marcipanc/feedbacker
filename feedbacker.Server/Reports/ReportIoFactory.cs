using feedbacker.Application;
using feedbacker.Infrastructure;

namespace feedbacker.Server.Reports;

public class UnsupportedFileFormatException(string filename)
    : AppException($"Unsupported file format: {Path.GetExtension(filename)}");

public class ReportIoFactory : IReportIoFactory
{
    private const string Xlsx = ".xlsx";

    public IDataReader CreateReader(string fileName, Stream input)
    {
        var extension = GetExtension(fileName);

        return extension switch
        {
            Xlsx => new XlsxDataReader(input),
            _ => throw new UnsupportedFileFormatException(fileName),
        };    
    }

    public IDataExporter CreateExporter(string fileName, Stream output)
    {
        var extension = GetExtension(fileName);

        return extension switch
        {
            Xlsx => new XlsxDataExporter(output),
            _ => throw new UnsupportedFileFormatException(fileName),
        };    
    }
    
    private static string GetExtension(string fileName) =>
        Path.GetExtension(fileName).ToLowerInvariant();    
}