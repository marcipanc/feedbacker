using feedbacker.Application;
using LiteDB;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace feedbacker.Infrastructure.Repository;

internal class StoredReport
{
    public Guid Id { get; init; }     
    public Guid UserId { get; init; } 
    public DateTime CreatedAt { get; init; }
    public required string ReportJson { get; init; }   
}

public class ReportRepository(ILiteDbContext context) : IReportRepository
{
    private ILiteCollection<StoredReport> Reports 
        => context.Database.GetCollection<StoredReport>("reports"); 
    
    public Task<ReportId> SaveAsync(ReportId reportId, UserId userId, SurveyReport report, CancellationToken ct = default)
    {
        var entity = new StoredReport 
        { 
            Id = reportId.Value, 
            UserId = userId.Value, 
            CreatedAt = DateTime.UtcNow, 
            ReportJson = JsonSerializer.Serialize(report)
        };
        
        Reports.Insert(entity);
        return Task.FromResult(reportId);
    }

    public Task<SurveyReport?> GetAsync(ReportId reportId, UserId userId,  CancellationToken ct = default)
    {
        var stored = Reports.FindById(reportId.Value);
        if (stored is null || stored.UserId != userId.Value)
            return Task.FromResult<SurveyReport?>(null);
        var report = JsonSerializer.Deserialize<SurveyReport>(stored.ReportJson);
        return Task.FromResult(report);
    }
}
