using feedbacker.Domain;
using feedbacker.Domain.Statistics;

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
    SurveyReport Build(IReadOnlyList<StudentResponse> responses,
        IEnumerable<MetricCalculationTask> tasks, IEnumerable<CommentTask> commentTasks);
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

public interface IAuthService
{
    Task<UserAccount> RegisterAsync(string username, string password, CancellationToken ct = default);
    Task<UserAccount?> LoginAsync(string username, string password, CancellationToken ct = default);
}

public interface IUserRepository
{
    Task<UserAccount?> GetByUsernameAsync(string username, CancellationToken ct = default);
    Task<bool> ExistsAsync(UserId userId, CancellationToken ct = default);
    Task AddAsync(UserAccount user, CancellationToken ct = default);
}