namespace feedbacker.Infrastructure;

public enum ColumnRole
{
    IgnorePersonalData,
    GroupKey,
    ScaleScore,
    FrequencyScore,
    NetPromoterScore,
    MultiSelect,
    SubgroupMarker,
    PracticeInstructorSelector,
    CategoricalAnswer,
    Comment
}

public sealed record ColumnMappingRule(
    string HeaderPattern,
    bool IsRegex,
    ColumnRole Role,
    bool IsRequired,
    string? SubjectName,
    string? MetricCode,
    string? InstructorName,
    string? PracticeSelectorHeaderPattern);

public sealed class ColumnMappingConfiguration
{
    private readonly IReadOnlyList<string> _ignoredCommentTokens;
    private readonly IReadOnlyList<ColumnMappingRule> _columnRules;

    public string SemesterName { get; }

    public char MultiSelectSeparator { get; }

    public IReadOnlyList<string> IgnoredCommentTokens => _ignoredCommentTokens;

    public IReadOnlyList<ColumnMappingRule> ColumnRules => _columnRules;

    public ColumnMappingConfiguration(
        string semesterName,
        char multiSelectSeparator,
        IEnumerable<string> ignoredCommentTokens,
        IEnumerable<ColumnMappingRule> columnRules)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(semesterName);
        ArgumentNullException.ThrowIfNull(ignoredCommentTokens);
        ArgumentNullException.ThrowIfNull(columnRules);

        var normalizedRules = NormalizeRules(columnRules);
        ValidateRequiredGroupRule(normalizedRules);

        SemesterName = semesterName.Trim();
        MultiSelectSeparator = multiSelectSeparator;
        _ignoredCommentTokens = NormalizeTokens(ignoredCommentTokens);
        _columnRules = normalizedRules;
    }

    private static IReadOnlyList<ColumnMappingRule> NormalizeRules(IEnumerable<ColumnMappingRule> columnRules)
    {
        var result = new List<ColumnMappingRule>();
        foreach (var rule in columnRules)
        {
            ArgumentNullException.ThrowIfNull(rule);
            if (string.IsNullOrWhiteSpace(rule.HeaderPattern))
            {
                throw new ArgumentException("Column header pattern cannot be empty.", nameof(columnRules));
            }

            var normalizedRule = rule with
            {
                HeaderPattern = rule.HeaderPattern.Trim(),
                SubjectName = NormalizeOptional(rule.SubjectName),
                MetricCode = NormalizeOptional(rule.MetricCode),
                InstructorName = NormalizeOptional(rule.InstructorName),
                PracticeSelectorHeaderPattern = NormalizeOptional(rule.PracticeSelectorHeaderPattern)
            };
            result.Add(normalizedRule);
        }

        return result;
    }

    private static IReadOnlyList<string> NormalizeTokens(IEnumerable<string> tokens) =>
        tokens
            .Where(token => !string.IsNullOrWhiteSpace(token))
            .Select(token => token.Trim().ToLowerInvariant())
            .Distinct()
            .ToArray();

    private static void ValidateRequiredGroupRule(IReadOnlyList<ColumnMappingRule> rules)
    {
        var hasGroupRule = rules.Any(rule => rule.Role == ColumnRole.GroupKey);
        if (!hasGroupRule)
        {
            throw new ArgumentException("Configuration must include at least one GroupKey column rule.", nameof(rules));
        }
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
}