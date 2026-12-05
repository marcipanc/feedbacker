namespace feedbacker.Domain;

public class StatisticResult
{
    public string StatisticName { get; set; } = string.Empty;
    public string? GroupName { get; set; }
    public string? SubjectName { get; set; }
    public int ResponsesCount { get; set; }
    public double? Value { get; set; }
}