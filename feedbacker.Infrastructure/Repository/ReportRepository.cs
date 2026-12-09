using feedbacker.Application;
using LiteDB;

namespace feedbacker.Infrastructure.Repository;

internal class StoredReport
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public required SurveyReport Report { get; set; }   
}

public class ReportRepository(ILiteDbContext context) : IReportRepository
{
    private ILiteCollection<StoredReport> Reports => context.Database.GetCollection<StoredReport>("reports"); 
    
    public Task<Guid> SaveAsync(Guid reportId, Guid userId, SurveyReport report, CancellationToken ct = default)
    {
        Reports.Insert(reportId, new StoredReport { Id = reportId, UserId = userId, 
                                                        CreatedAt = DateTime.UtcNow, Report = report });
        return Task.FromResult(reportId);
    }

    public Task<SurveyReport> GetAsync(Guid reportId, CancellationToken ct = default)
        => Task.FromResult(Reports.FindById(reportId).Report);
}