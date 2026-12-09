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
    Task<UploadResult> ProcessAsync(Guid userId, IDataReader reader, CancellationToken ct = default);
    Task<LoadResult> LoadAsync(Guid userId, IDataExporter exporter, CancellationToken ct = default);
}

public interface IReportRepository
{
    Task<Guid> SaveAsync(Guid reportId, Guid userId, SurveyReport report, CancellationToken ct = default);
    Task<SurveyReport> GetAsync(Guid reportId, CancellationToken ct = default);
}