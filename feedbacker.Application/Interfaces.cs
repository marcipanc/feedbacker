using feedbacker.Domain;

namespace feedbacker.Application;

public interface IDataReader
{
    Task<StudentResponse> ReadAsync(CancellationToken ct = default);
}

public interface IDataExporter
{
    Task ExportAsync(StatisticResult calculatedData, CancellationToken ct = default);
}

public interface IStatisticsCalculator
{   
    StatisticResult Calculate(StudentResponse rawData);
}

public interface IStatisticsProcessor
{
    Task<UploadResult> ProcessAsync(IDataReader reader, IDataExporter exporter, CancellationToken ct = default);
}