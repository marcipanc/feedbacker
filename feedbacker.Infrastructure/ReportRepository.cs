using feedbacker.Application;

namespace feedbacker.Infrastructure;

public class ReportRepository : IReportRepository
{
    public Task SaveAsync(Guid id, SurveyReport report, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public Task<SurveyReport> LoadAsync(Guid id, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }
}