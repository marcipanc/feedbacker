namespace feedbacker.Domain;

public class ChoiceShareCalculator : IStatisticCalculator
{
    private readonly string targetOption;

    public string Name { get; }

    public ChoiceShareCalculator(string name, string targetOption)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Calculator name cannot be empty.", nameof(name));

        if (string.IsNullOrWhiteSpace(targetOption))
            throw new ArgumentException("Target option cannot be empty.", nameof(targetOption));

        Name = name;
        this.targetOption = targetOption.Trim();
    }

    public StatisticResult Calculate(IEnumerable<StudentResponse> studentResponses, StatisticFilter context)
    {
        ArgumentNullException.ThrowIfNull(studentResponses);
        ArgumentNullException.ThrowIfNull(context);

        var filteredRespondents = ResponseFilterHelper
            .FilterByGroup(studentResponses, context.GroupFilter)
            .ToList();

        var matchingAnswers = ResponseFilterHelper
            .GetRawAnswers(filteredRespondents, context)
            .ToList();

        var votesCount = matchingAnswers.Count(HasTargetOption);
        double? sharePercent = filteredRespondents.Count == 0
            ? null
            : Math.Round((double)votesCount / filteredRespondents.Count * 100.0, 2, MidpointRounding.AwayFromZero);

        return new StatisticResult
        {
            StatisticName = Name,
            GroupName = context.GroupFilter,
            SubjectName = context.SubjectFilter,
            ResponsesCount = votesCount,
            Value = sharePercent
        };
    }

    private bool HasTargetOption(string rawValue)
    {
        return rawValue
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(option => option.Trim())
            .Any(option => string.Equals(option, targetOption, StringComparison.OrdinalIgnoreCase));
    }
}