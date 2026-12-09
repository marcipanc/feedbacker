namespace feedbacker.Application;

public class StatisticsProcessor(
    ISurveyReportBuilder surveyReportBuilder,
    IReportRepository repository
) : IStatisticsProcessor
{
    public async Task<UploadResult> ProcessAsync(Guid userId, IDataReader reader, CancellationToken ct = default)
    {
        var reportId = Guid.NewGuid();
        var rawData = await reader.ReadAsync(ct);
        var result = surveyReportBuilder.Build(rawData);
        await repository.SaveAsync(reportId, userId, result,  ct);

        return new UploadResult(reportId, result.ProcessedRows, "Success"); // Пока не оч информативно, но можно вытащить reportId
    }

    public async Task<LoadResult> LoadAsync(Guid reportId, IDataExporter exporter, CancellationToken ct = default)
    {
        var report = await repository.GetAsync(reportId, ct);
        await exporter.ExportAsync(report, ct);
        
        return new LoadResult(reportId, report.ProcessedRows, "Success"); // Надо подумать, что нужно вытаскивать после загрузки
    }
}