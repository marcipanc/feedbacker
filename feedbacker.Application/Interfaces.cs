namespace feedbacker.Application;

public interface IDataReader
{
    Task<IStatisticsData> ReadAsync(CancellationToken ct = default);
}

public interface IDataExporter
{
    Task ExportAsync(IStatisticsResult calculatedData, CancellationToken ct = default);
}

public interface IStatisticsCalculator
{   
    IStatisticsResult Calculate(IStatisticsData rawData);
}

public interface IStatisticsProcessor
{
    Task<UploadResult> ProcessAsync(Stream fileStream, string fileName, CancellationToken ct = default);
}