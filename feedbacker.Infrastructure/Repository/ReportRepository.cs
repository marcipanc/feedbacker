using feedbacker.Application;
using LiteDB;

namespace feedbacker.Infrastructure.Repository;

internal class StoredReport
{
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public required SurveyReport Report { get; set; }   
}

public class ReportRepository(ILiteDbContext context) : IReportRepository
{
    private ILiteCollection<StoredReport> Reports => context.Database.GetCollection<StoredReport>("reports"); 
    
    public Task<Guid> SaveAsync(Guid id, SurveyReport report, CancellationToken ct = default)
    {
        Reports.Insert(id, new StoredReport { Id = id, CreatedAt = DateTime.UtcNow, Report = report });
        return Task.FromResult(id);
    }

    public Task<SurveyReport> LoadAsync(Guid id, CancellationToken ct = default)
        => Task.FromResult(Reports.FindById(id).Report);
}