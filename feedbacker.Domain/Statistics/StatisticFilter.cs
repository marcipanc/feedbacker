namespace feedbacker.Domain;

public class StatisticFilter
{
    public string? GroupFilter { get; set; }
    public IReadOnlyCollection<string>? GroupFilters { get; set; }
    public string? SubjectFilter { get; set; }
    public string? QuestionTitleFilter { get; set; }
    public string? RequiredAnswerTitle { get; set; }
    public string? RequiredAnswerValue { get; set; }

    public string? GetEffectiveGroupName()
    {
        var patterns = GetGroupPatterns();
        return patterns.Count == 0
            ? null
            : string.Join(", ", patterns);
    }

    internal IReadOnlyList<string> GetGroupPatterns()
    {
        var patterns = new List<string>();

        if (!string.IsNullOrWhiteSpace(GroupFilter))
            patterns.AddRange(SplitPatterns(GroupFilter));

        if (GroupFilters is not null)
        {
            foreach (var item in GroupFilters)
            {
                if (!string.IsNullOrWhiteSpace(item))
                    patterns.AddRange(SplitPatterns(item));
            }
        }

        return patterns;
    }

    private static IEnumerable<string> SplitPatterns(string rawPattern) =>
        rawPattern
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Trim())
            .Where(part => part.Length > 0);
}