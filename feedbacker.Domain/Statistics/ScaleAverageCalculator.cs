namespace feedbacker.Domain;

public class ScaleAverageCalculator : IStatisticCalculator
{
    private readonly int minScore;
    private readonly int maxScore;

    public string Name { get; }

    public ScaleAverageCalculator(string name, int minScore, int maxScore)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Calculator name cannot be empty.", nameof(name));

        if (minScore >= maxScore)
            throw new ArgumentException("Min score must be less than max score.");

        Name = name;
        this.minScore = minScore;
        this.maxScore = maxScore;
    }

    public StatisticResult Calculate(IEnumerable<StudentResponse> studentResponses, StatisticFilter context)
    {
        ArgumentNullException.ThrowIfNull(studentResponses);
        ArgumentNullException.ThrowIfNull(context);

        var scores = ResponseFilterHelper
            .GetRawAnswers(studentResponses, context)
            .Select(ParseScore)
            .ToList();

        double? average = scores.Count == 0
            ? null
            : Math.Round(scores.Average(), 2, MidpointRounding.AwayFromZero);

        return new StatisticResult
        {
            StatisticName = Name,
            GroupName = context.GetEffectiveGroupName(),
            SubjectName = context.SubjectFilter,
            ResponsesCount = scores.Count,
            Value = average
        };
    }

    private int ParseScore(string rawValue)
    {
        if (!int.TryParse(rawValue, out var score))
            throw new FormatException($"Value '{rawValue}' is not a valid integer score.");

        if (score < minScore || score > maxScore)
            throw new ArgumentOutOfRangeException(
                nameof(rawValue),
                $"Score {score} is outside valid range [{minScore}..{maxScore}].");

        return score;
    }
}