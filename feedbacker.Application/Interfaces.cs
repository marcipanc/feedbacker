using feedbacker.Domain;

namespace feedbacker.Application;

public interface IDataReader
{
    Task<IReadOnlyList<StudentResponse>> ReadAsync(CancellationToken ct = default);
}

public interface IDataExporter
{
    Task ExportAsync(SurveyReport report, CancellationToken ct = default);
}

public interface ISurveyReportBuilder
{   
    SurveyReport Build(IReadOnlyList<StudentResponse> responses);
}

public interface IStatisticsProcessor
{
    Task<UploadResult> ProcessAsync(UserId userId, IDataReader reader, CancellationToken ct = default);
    Task<LoadResult> LoadAsync(ReportId reportId, IDataExporter exporter, CancellationToken ct = default);
}

public interface IReportRepository
{
    Task<ReportId> SaveAsync(ReportId reportId, UserId userId, SurveyReport report, CancellationToken ct = default);
    Task<SurveyReport?> GetAsync(ReportId reportId, CancellationToken ct = default);
}