namespace feedbacker.Application;

interface IDataReader
{
    Task<IStatisticsData> ReadAsync(CancellationToken cancellationToken = default);
}

interface IDataExporter
{
    Task ExportAsync(IStatisticsResult calculatedData, CancellationToken cancellationToken = default);
}

interface IStatisticsCalculator
{   
    IStatisticsResult Calculate(IStatisticsData rawData);
}

interface IStatisticsProcessor
{
    void Process();
}