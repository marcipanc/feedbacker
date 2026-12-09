namespace feedbacker.Infrastructure.Repository;

public class LiteDbOptions
{
    public const string SectionName = "LiteDb";
    public string DatabaseLocation { get; set; } = "App_Data/reports.db";
}