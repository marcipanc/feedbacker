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
    
    public Task<ReportId> SaveAsync(ReportId reportId, UserId userId, SurveyReport report, CancellationToken ct = default)
    {
        var entity = new StoredReport 
        { 
            Id = reportId.Value, 
            UserId = userId.Value, 
            CreatedAt = DateTime.UtcNow, 
            Report = report 
        };
        
        Reports.Insert(entity);
        return Task.FromResult(reportId);
    }

    public Task<SurveyReport?> GetAsync(ReportId reportId, CancellationToken ct = default)
    {
        var stored = Reports.FindById(reportId.Value);
        return Task.FromResult(stored?.Report);
    }
}
