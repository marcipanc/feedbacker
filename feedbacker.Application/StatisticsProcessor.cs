namespace feedbacker.Application;

public class StatisticsProcessor(
    ISurveyReportBuilder surveyReportBuilder
) : IStatisticsProcessor
{
    public async Task<UploadResult> ProcessAsync(IDataReader reader, IDataExporter exporter, CancellationToken ct = default)
    {
        var rawData = await reader.ReadAsync(ct);
        var result = surveyReportBuilder.Build(rawData);
        await exporter.ExportAsync(result, ct);

        return new UploadResult("", 5, "");
    }
}