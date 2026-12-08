namespace feedbacker.Application;

public class StatisticsProcessor(
    IStatisticsCalculator statisticsCalculator,
    IDataReader reader,
    IDataExporter exporter
) : IStatisticsProcessor
{
    public async Task<UploadResult> ProcessAsync(IDataReader reader, IDataExporter exporter, CancellationToken ct = default)
    {
        var rawData = await reader.ReadAsync(ct);
        var result = statisticsCalculator.Calculate(rawData);
        await exporter.ExportAsync(result, ct);

        return new UploadResult("", 5, "");
    }
}