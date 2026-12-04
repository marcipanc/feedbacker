namespace feedbacker.Application;

public interface IDataReader
{
    Task<IStatisticsData> ReadAsync(CancellationToken cancellationToken = default);
}

public interface IDataExporter
{
    Task ExportAsync(IStatisticsResult calculatedData, CancellationToken cancellationToken = default);
}

public interface IStatisticsCalculator
{   
    IStatisticsResult Calculate(IStatisticsData rawData);
}

public interface IStatisticsProcessor
{
    void Process();
}