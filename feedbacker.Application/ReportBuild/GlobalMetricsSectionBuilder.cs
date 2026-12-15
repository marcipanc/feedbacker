using feedbacker.Domain;

namespace feedbacker.Application;

public class GlobalMetricsSectionBuilder
{
    public NpsSection BuildNpsSection(
        IReadOnlyList<StudentResponse> responses,
        IReadOnlyList<StatisticResult> metricResults)
    {
        var npsResult = metricResults.FirstOrDefault(r => r.StatisticName == "NPS");

        var npsQuestion = responses
            .SelectMany(r => r.Subjects.Values)
            .SelectMany(s => s.Answers)
            .FirstOrDefault(a => a.QuestionTitle != null &&
                                 a.QuestionTitle.Contains("Какова вероятн", StringComparison.OrdinalIgnoreCase))
            ?.QuestionTitle ?? "Вопрос NPS";

        var distribution = new int[11];
        foreach (var student in responses)
        {
            var answer = student.Subjects.Values
                .SelectMany(s => s.Answers)
                .FirstOrDefault(a => a.QuestionTitle == npsQuestion);

            if (answer?.RawValue != null &&
                int.TryParse(answer.RawValue, out var score) &&
                score >= 0 && score <= 10)
            {
                distribution[score]++;
            }
        }

        return new NpsSection(
            Question: npsQuestion,
            TotalResponses: npsResult?.ResponsesCount ?? 0,
            Distribution: distribution,
            Value: npsResult?.Value
        );
    }

    public List<BestCourseRow> BuildBestCourses(IReadOnlyList<StatisticResult> metricResults)
    {
        return metricResults
            .Where(r => r.StatisticName.StartsWith("Лучший курс: ", StringComparison.OrdinalIgnoreCase))
            .Select(r => new BestCourseRow(
                Subject: r.StatisticName.Substring("Лучший курс: ".Length).Trim(),
                Votes: r.ResponsesCount,
                Percent: r.Value ?? 0
            ))
            .OrderByDescending(b => b.Votes)
            .ToList();
    }
}