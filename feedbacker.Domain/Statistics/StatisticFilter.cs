namespace feedbacker.Domain;

public class StatisticFilter
{
    public string? GroupFilter { get; set; }
    public string? SubjectFilter { get; set; }
    public string? QuestionTitleFilter { get; set; }
    public string? RequiredAnswerTitle { get; set; }
    public string? RequiredAnswerValue { get; set; }
}