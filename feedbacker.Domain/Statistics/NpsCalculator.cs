namespace feedbacker.Domain;

public class NpsCalculator : IStatisticCalculator
{
    private const int MinScore = 0;
    private const int MaxScore = 10;
    private const int DetractorMaxScore = 6;
    private const int PromoterMinScore = 9;

    public string Name => "NPS";

    public StatisticResult Calculate(IEnumerable<StudentResponse> studentResponses, StatisticFilter context)
    {
        ArgumentNullException.ThrowIfNull(studentResponses);
        ArgumentNullException.ThrowIfNull(context);

        var scores = ResponseFilterHelper
            .GetRawAnswers(studentResponses, context)
            .Select(ParseNpsScore)
            .ToList();

        double? npsValue = scores.Count == 0
            ? null
            : ComputeNps(scores);

        return new StatisticResult
        {
            StatisticName = Name,
            GroupName = context.GetEffectiveGroupName(),
            SubjectName = context.SubjectFilter,
            ResponsesCount = scores.Count,
            Value = npsValue
        };
    }

    private static int ParseNpsScore(string rawValue)
    {
        if (!int.TryParse(rawValue, out var score))
            throw new FormatException($"Value '{rawValue}' is not a valid NPS score.");

        if (score < MinScore || score > MaxScore)
            throw new ArgumentOutOfRangeException(
                nameof(rawValue),
                $"NPS score {score} must be between {MinScore} and {MaxScore}.");

        return score;
    }

    private static double ComputeNps(List<int> scores)
    {
        var promotersCount = scores.Count(score => score >= PromoterMinScore);
        var detractorsCount = scores.Count(score => score <= DetractorMaxScore);
        var promotersPercent = (double)promotersCount / scores.Count * 100.0;
        var detractorsPercent = (double)detractorsCount / scores.Count * 100.0;
        return Math.Round(promotersPercent - detractorsPercent, 2, MidpointRounding.AwayFromZero);
    }
}