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

        if (string.IsNullOrWhiteSpace(context.SubjectFilter))
            throw new ArgumentException("SubjectFilter must be specified.", nameof(context));

        if (string.IsNullOrWhiteSpace(context.QuestionTitleFilter))
            throw new ArgumentException("QuestionTitleFilter must be specified.", nameof(context));

        var eligibleResponses = GetEligibleResponses(studentResponses, context).ToList();
        var matchingAnswers = eligibleResponses
            .Select(response => ResponseFilterHelper.FindSubject(response, context.SubjectFilter))
            .Where(subject => subject is not null)
            .SelectMany(subject => subject!.Answers)
            .Where(answer => ResponseFilterHelper.IsSameTitle(answer.QuestionTitle, context.QuestionTitleFilter))
            .Where(answer => !string.IsNullOrWhiteSpace(answer.RawValue))
            .Select(answer => answer.RawValue!.Trim());

        var votesCount = matchingAnswers.Count(HasTargetOption);
        double? sharePercent = eligibleResponses.Count == 0
            ? null
            : Math.Round((double)votesCount / eligibleResponses.Count * 100.0, 2, MidpointRounding.AwayFromZero);

        return new StatisticResult
        {
            StatisticName = Name,
            GroupName = context.GetEffectiveGroupName(),
            SubjectName = context.SubjectFilter,
            ResponsesCount = votesCount,
            Value = sharePercent
        };
    }

    private static IEnumerable<StudentResponse> GetEligibleResponses(
        IEnumerable<StudentResponse> responses,
        StatisticFilter context)
    {
        var groupFiltered = ResponseFilterHelper.FilterByGroup(responses, context);
        if (string.IsNullOrWhiteSpace(context.RequiredAnswerTitle))
            return groupFiltered;

        return ResponseFilterHelper
            .GetMatchingSubjects(groupFiltered, context)
            .Select(entry => entry.Response);
    }

    private bool HasTargetOption(string rawValue)
    {
        return rawValue
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(option => option.Trim())
            .Any(option => string.Equals(option, targetOption, StringComparison.OrdinalIgnoreCase));
    }
}