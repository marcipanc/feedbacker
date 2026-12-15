using feedbacker.Domain;

namespace feedbacker.Application;

public class SubjectSectionsBuilder(SurveyGroups groups)
{
    public List<SubjectSection> Build(
        IReadOnlyList<StudentResponse> responses,
        IReadOnlyList<StatisticResult> metricResults,
        IReadOnlyList<CommentItem> commentResults)
    {
        var sections = new List<SubjectSection>();
        var subjects = responses.SelectMany(r => r.Subjects.Keys).Distinct();

        foreach (var subject in subjects)
        {
            if (string.Equals(subject, "General", StringComparison.OrdinalIgnoreCase))
                continue;

            var subjectMetrics = metricResults
                .Where(r => r.SubjectName == subject && !MetricRules.IsGlobalMetric(r))
                .ToList();

            if (subjectMetrics.Count == 0) continue;

            var mainTable = BuildTable(subject, responses, subjectMetrics);

            var subjectComments = commentResults
                .Where(c => string.Equals(c.SubjectName, subject, StringComparison.OrdinalIgnoreCase) &&
                            !string.IsNullOrWhiteSpace(c.Text))
                .GroupBy(c => (c.GroupName, c.QuestionTitle, c.Text))
                .Select(g =>
                {
                    var isFree = g.Key.QuestionTitle.Contains("Свободный", StringComparison.OrdinalIgnoreCase);

                    if (isFree)
                    {
                        return new SubjectComment(
                            Group: g.Key.GroupName,
                            Text: g.Key.Text,
                            ExtraInfo: new Dictionary<string, string?>());
                    }

                    return new SubjectComment(
                        Group: g.Key.GroupName,
                        Text: null,
                        ExtraInfo: new Dictionary<string, string?>
                        {
                            [g.Key.QuestionTitle] = g.Key.Text
                        });
                })
                .ToList();

            sections.Add(new SubjectSection(
                Subject: subject,
                TotalResponses: mainTable.TotalRow?.ResponsesCount ?? 0,
                MainTable: mainTable,
                AdditionalTables: new List<SubjectTable>(),
                Charts: new List<ChartData>(),
                Comments: subjectComments
            ));
        }

        return sections;
    }

    private SubjectTable BuildTable(
        string subject,
        IReadOnlyList<StudentResponse> responses,
        List<StatisticResult> subjectResults)
    {
        var isSubgroupSubject = SurveyGroups.IsSubgroupBasedSubject(subject);

        var headers = subjectResults
            .Select(r => r.StatisticName.Replace($"{subject}: ", ""))
            .Distinct()
            .ToList();

        var groupRows = subjectResults
            .Where(r => r.GroupName != null)
            .Where(r => isSubgroupSubject
                ? groups.IsSubgroupName(r.GroupName!)
                : groups.IsCombinedGroupName(r.GroupName!))
            .GroupBy(r => r.GroupName!)
            .Select(g =>
            {
                var metrics = g
                    .GroupBy(k => k.StatisticName.Replace($"{subject}: ", ""))
                    .ToDictionary(
                        mg => mg.Key,
                        mg => mg.First().Value);

                var textMetrics = new Dictionary<string, string?>();
                if (subject.Contains("Тервер", StringComparison.OrdinalIgnoreCase))
                {
                    textMetrics["Практик 1"] = "Имя Фамилия";
                    textMetrics["Практик 2"] = "Имя Фамилия";
                }

                return new SubjectGroupRow(
                    Group: g.Key,
                    ResponsesCount: groups.CountResponsesForSubject(responses, subject, g.Key),
                    NumericMetrics: metrics,
                    TextMetrics: textMetrics);
            })
            .ToList();

        var totalResults = subjectResults
            .Where(r => r.GroupName == null)
            .ToList();

        var totalMetrics = totalResults
            .GroupBy(k => k.StatisticName.Replace($"{subject}: ", ""))
            .ToDictionary(
                mg => mg.Key,
                mg => mg.First().Value);

        var totalRow = new SubjectGroupRow(
            Group: "Всего",
            ResponsesCount: groups.CountResponsesForSubject(responses, subject, null),
            NumericMetrics: totalMetrics,
            TextMetrics: new Dictionary<string, string?>());

        return new SubjectTable(headers, groupRows, totalRow);
    }
}