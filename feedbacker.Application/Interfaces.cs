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
    Task<UploadResult> ProcessAsync(IDataReader reader, IDataExporter exporter, CancellationToken ct = default);
}

public interface IReportRepository
{
    Task<Guid> SaveAsync(Guid id, SurveyReport report, CancellationToken ct = default);
    Task<SurveyReport> LoadAsync(Guid id, CancellationToken ct = default);
}