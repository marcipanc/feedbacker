using feedbacker.Domain;
namespace feedbacker.Application;

public class SummarySectionBuilder(SurveyGroups groups)
{
    public SummarySection Build(
        IReadOnlyList<StudentResponse> responses,
        IReadOnlyList<StatisticResult> metricResults,
        List<BestCourseRow> bestCourses)
    {
        var subjectSummaryRows = metricResults
            .Where(r => r.SubjectName != null && r.GroupName == null && !MetricRules.IsGlobalMetric(r))
            .GroupBy(r => r.SubjectName!)
            .Select(g =>
            {
                var bestCourse = bestCourses.FirstOrDefault(b => IsSameSubject(b.Subject, g.Key));

                var rawMetrics = g.ToDictionary(
                    r => r.StatisticName.Replace($"{g.Key}: ", "").Trim(),
                    r => r.Value);

                var scores = new Dictionary<string, double?>
                {
                    ["Лектор"] = rawMetrics.TryGetValue("Лектор", out var lecturer) ? lecturer : null,
                    ["Практик"] = ExtractPractitionerScore(g.Key, g),
                    ["Полезность лекций"] = rawMetrics.TryGetValue("Полезность лекций", out var usefulnessLectures) ? usefulnessLectures : null,
                    ["Полезность практик"] = rawMetrics.TryGetValue("Полезность практик", out var usefulnessPractices) ? usefulnessPractices : null
                };

                return new SubjectSummaryRow(
                    Subject: g.Key!,
                    BestCourseVotes: bestCourse?.Votes ?? 0,
                    BestCoursePercent: bestCourse?.Percent ?? 0,
                    Scores: scores
                );
            })
            .ToList();

        var groupScoresRows = metricResults
            .Where(r => r.SubjectName != null &&
                        r.GroupName != null &&
                        !MetricRules.IsGlobalMetric(r) &&
                        groups.IsCombinedGroupName(r.GroupName!))
            .GroupBy(r => r.GroupName!)
            .Select(g => new GroupScoresRow(
                Group: g.Key,
                ResponsesCount: groups.CountResponsesForGroup(responses, g.Key),
                ScoreBySubject: g
                    .GroupBy(x => x.SubjectName!)
                    .ToDictionary(
                        sg => sg.Key,
                        sg => ExtractPractitionerScore(sg.Key, sg))
            ))
            .ToList();

        var streamTotalResults = metricResults
            .Where(r => r.SubjectName != null && r.GroupName == null && !MetricRules.IsGlobalMetric(r))
            .ToList();

        var streamTotal = new GroupScoresRow(
            Group: "Весь поток",
            ResponsesCount: responses.Count,
            ScoreBySubject: streamTotalResults
                .GroupBy(x => x.SubjectName!)
                .ToDictionary(
                    sg => sg.Key,
                    sg => ExtractPractitionerScore(sg.Key, sg))
        );

        return new SummarySection(subjectSummaryRows, groupScoresRows, streamTotal, bestCourses);
    }

    private static double? ExtractPractitionerScore(
        string subject,
        IEnumerable<StatisticResult> subjectResults)
    {
        var list = subjectResults.ToList();

        var exact = list.FirstOrDefault(r =>
            string.Equals(r.StatisticName.Replace($"{subject}: ", "").Trim(),
                "Практик", StringComparison.OrdinalIgnoreCase));

        if (exact != null)
            return exact.Value;

        var practitioners = list
            .Where(r => r.StatisticName.Contains("Практик", StringComparison.OrdinalIgnoreCase) && r.Value.HasValue)
            .Select(r => r.Value!.Value)
            .ToList();

        return practitioners.Count > 0
            ? Math.Round(practitioners.Average(), 2)
            : null;
    }

    private static bool IsSameSubject(string courseOption, string subjectKey)
    {
        var a = courseOption.ToLowerInvariant();
        var b = subjectKey.ToLowerInvariant();

        if (a.Contains(b) || b.Contains(a))
            return true;

        if (b.Contains("дискрет") && a.Contains("дискрет")) return true;
        if (b.Contains("матан") && (a.Contains("матем") || a.Contains("анализ"))) return true;
        if (b.Contains("тервер") && (a.Contains("вероятн") || a.Contains("теория вероят"))) return true;
        if (b.Contains("питон") && (a.Contains("python") || a.Contains("питон"))) return true;
        if (b.Contains("сети") && (a.Contains("сет") || a.Contains("протокол"))) return true;
        if (b.Contains("ооп") && (a.Contains("ооп") || a.Contains("проектирован"))) return true;
        if (b.Contains("проект") && a.Contains("проект")) return true;
        if (b.Contains("софт") && (a.Contains("психолог") || a.Contains("софт") || a.Contains("социолог"))) return true;

        return false;
    }
}