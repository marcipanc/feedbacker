using feedbacker.Application.Builders;
using feedbacker.Application.StatiscicsFilter;

namespace feedbacker.Application;

public class StatisticsProcessor(
    ISurveyReportBuilder surveyReportBuilder,
    IReportRepository repository
) : IStatisticsProcessor
{
    public async Task<UploadResult> ProcessAsync(UserId userId, IDataReader reader, CancellationToken ct = default)
    {
        var reportId = ReportId.New();
        var rawData = await reader.ReadAsync(ct);
        var builder = new SurveyMetricsBuilder();
        var commentBuilber = new CommentTaskBuilder();
        var tasks = builder.BuildTasks(rawData);
        var comments = commentBuilber.BuildTasks(rawData);
        var result = surveyReportBuilder.Build(rawData, tasks, comments);
        await repository.SaveAsync(reportId, userId, result,  ct);

        return new UploadResult(reportId.Value, result.Info.TotalResponses, "Success"); // Пока не оч информативно, но можно вытащить reportId
    }

    public async Task<LoadResult> LoadAsync(ReportId reportId, IDataExporter exporter, CancellationToken ct = default)
    {
        var report = await repository.GetAsync(reportId, ct);
        if (report is null)
            throw new KeyNotFoundException($"Report {reportId.Value} not found");
            
        await exporter.ExportAsync(report, ct);
        
        return new LoadResult(reportId.Value, report.Info.TotalResponses, "Success"); // Надо подумать, что нужно вытаскивать после загрузки
    }
}