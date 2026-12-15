using feedbacker.Domain;
using feedbacker.Domain.Statistics;
using feedbacker.Application.StatiscicsFilter;
namespace feedbacker.Application;

public class SurveyReportBuilder : ISurveyReportBuilder
{
    private readonly HeaderExtractor _extractor = new();

    private readonly Dictionary<string, List<string>> _groupsMap = new()
    {
        { "ФТ 201", new List<string> { "ФТ 201-1", "ФТ 201-2" } },
        { "ФТ 202", new List<string> { "ФТ 202-1", "ФТ 202-2" } },
        { "ФТ 203", new List<string> { "ФТ 203-1", "ФТ 203-2" } },
        { "ФТ 204", new List<string> { "ФТ 204-1", "ФТ 204-2" } }
    };

    public SurveyReport Build(IReadOnlyList<StudentResponse> responses)
    {
        ArgumentNullException.ThrowIfNull(responses);

        var normalizedResponses = NormalizeMultiSelectAnswers(responses);

        var metricsBuilder = new SurveyMetricsBuilder();
        var metricTasks = metricsBuilder.BuildTasks(normalizedResponses);

        var commentsBuilder = new CommentTaskBuilder();
        var commentTasks = commentsBuilder.BuildTasks(normalizedResponses);

        var statsRunner = new SurveyStatisticsRunner();
        var metricResults = statsRunner.CalculateAll(normalizedResponses, metricTasks);

        var commentsRunner = new CommentCollectorAll();
        var commentResults = commentsRunner.CollectAll(normalizedResponses, commentTasks);

        var info = new ReportInfo(
            Semester: "3 семестр 2025-2026",
            TotalResponses: normalizedResponses.Count,
            ScaleMin: 0,
            ScaleMax: 4
        );

        var nps = BuildNpsSection(normalizedResponses, metricResults);
        var bestCourses = BuildBestCourses(metricResults);
        var subjectSections = BuildSubjectSections(normalizedResponses, metricResults, commentResults);
        var summary = BuildSummarySection(normalizedResponses, metricResults, bestCourses);

        var generalCommentsItems = commentResults
            .Where(c => string.IsNullOrEmpty(c.SubjectName) || c.SubjectName == "General")
            .Select(c => new GeneralComment(c.GroupName, c.Text))
            .ToList();
        var generalComments = new GeneralCommentsSection(generalCommentsItems);

        return new SurveyReport(info, summary, subjectSections, generalComments, nps);
    }

    private IReadOnlyList<StudentResponse> NormalizeMultiSelectAnswers(
        IReadOnlyList<StudentResponse> responses)
    {
        var bestCourseQuestion = _extractor.FindGlobalQuestion(responses, "Выбери 2-4");
        if (bestCourseQuestion == null)
            return responses;

        var (targetSubject, targetQuestionTitle) = bestCourseQuestion.Value;
        var normalized = new List<StudentResponse>(responses.Count);

        foreach (var response in responses)
        {
            var clonedSubjects = new Dictionary<string, SubjectData>(StringComparer.Ordinal);

            foreach (var (subjectName, subjectData) in response.Subjects)
            {
                var clonedAnswers = new List<QuestionAnswer>();

                foreach (var answer in subjectData.Answers)
                {
                    if (subjectName == targetSubject &&
                        ResponseFilterHelper.IsSameTitle(answer.QuestionTitle, targetQuestionTitle) &&
                        !string.IsNullOrWhiteSpace(answer.RawValue))
                    {
                        var parts = answer.RawValue.Split(
                            new[] { ',', ';', '\n' },
                            StringSplitOptions.RemoveEmptyEntries);

                        foreach (var part in parts)
                        {
                            var trimmed = part.Trim();
                            if (!string.IsNullOrEmpty(trimmed))
                            {
                                clonedAnswers.Add(new QuestionAnswer
                                {
                                    QuestionTitle = answer.QuestionTitle,
                                    RawValue = trimmed
                                });
                            }
                        }
                    }
                    else
                    {
                        clonedAnswers.Add(new QuestionAnswer
                        {
                            QuestionTitle = answer.QuestionTitle,
                            RawValue = answer.RawValue
                        });
                    }
                }

                clonedSubjects[subjectName] = new SubjectData
                {
                    SubjectName = subjectData.SubjectName,
                    Answers = clonedAnswers
                };
            }

            normalized.Add(new StudentResponse
            {
                Group = response.Group,
                Subjects = clonedSubjects
            });
        }

        return normalized;
    }

    private static bool IsGlobalMetric(StatisticResult r) =>
        r.StatisticName == "NPS" ||
        r.StatisticName.StartsWith("Лучший курс:", StringComparison.OrdinalIgnoreCase);

    private static bool IsSubgroupBasedSubject(string subjectName) =>
        subjectName.Contains("Тервер", StringComparison.OrdinalIgnoreCase) ||
        subjectName.Contains("ООП", StringComparison.OrdinalIgnoreCase);

    private bool IsSubgroupName(string groupName) =>
        _groupsMap.Values.SelectMany(x => x)
            .Any(s => string.Equals(s, groupName, StringComparison.OrdinalIgnoreCase));

    private bool IsCombinedGroupName(string groupName) =>
        _groupsMap.Keys.Any(k => string.Equals(k, groupName, StringComparison.OrdinalIgnoreCase));

    private NpsSection BuildNpsSection(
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

    private List<BestCourseRow> BuildBestCourses(IReadOnlyList<StatisticResult> metricResults)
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

    private List<SubjectSection> BuildSubjectSections(
        IReadOnlyList<StudentResponse> responses,
        IReadOnlyList<StatisticResult> metricResults,
        IReadOnlyList<CommentItem> commentResults)
    {
        var sections = new List<SubjectSection>();
        var subjects = responses.SelectMany(r => r.Subjects.Keys).Distinct();

        foreach (var subject in subjects)
        {
            var subjectMetrics = metricResults
                .Where(r => r.SubjectName == subject && !IsGlobalMetric(r))
                .ToList();

            if (subjectMetrics.Count == 0) continue;

            var mainTable = BuildTable(subject, responses, subjectMetrics);

            var subjectComments = commentResults
                .Where(c => c.SubjectName == subject)
                .Select(c => new SubjectComment(
                    Group: c.GroupName,
                    Text: c.Text,
                    ExtraInfo: new Dictionary<string, string?>()))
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

    private SummarySection BuildSummarySection(
        IReadOnlyList<StudentResponse> responses,
        IReadOnlyList<StatisticResult> metricResults,
        List<BestCourseRow> bestCourses)
    {
        var subjectSummaryRows = metricResults
            .Where(r => r.SubjectName != null && r.GroupName == null && !IsGlobalMetric(r))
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
                    ["Практик"] = rawMetrics.TryGetValue("Практик", out var practitioner) ? practitioner : null,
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

        // Правая таблица по подгруппам — только объединенные группы (ФТ 201, ФТ 202 и т.д.)
        var groupScoresRows = metricResults
            .Where(r => r.SubjectName != null &&
                        r.GroupName != null &&
                        !IsGlobalMetric(r) &&
                        IsCombinedGroupName(r.GroupName!))
            .GroupBy(r => r.GroupName!)
            .Select(g => new GroupScoresRow(
                Group: g.Key,
                ResponsesCount: CountResponsesForGroup(responses, g.Key),
                ScoreBySubject: g
                    .GroupBy(x => x.SubjectName!)
                    .ToDictionary(
                        sg => sg.Key,
                        sg => ExtractPractitionerScore(sg.Key, sg))
            ))
            .ToList();

        var streamTotalResults = metricResults
            .Where(r => r.SubjectName != null && r.GroupName == null && !IsGlobalMetric(r))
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
        var result = subjectResults.FirstOrDefault(r =>
        {
            var shortName = r.StatisticName.Replace($"{subject}: ", "").Trim();
            return string.Equals(shortName, "Практик", StringComparison.OrdinalIgnoreCase);
        });

        return result?.Value;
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

    private SubjectTable BuildTable(
        string subject,
        IReadOnlyList<StudentResponse> responses,
        List<StatisticResult> subjectResults)
    {
        var isSubgroupSubject = IsSubgroupBasedSubject(subject);

        var headers = subjectResults
            .Select(r => r.StatisticName.Replace($"{subject}: ", ""))
            .Distinct()
            .ToList();

        var groupRows = subjectResults
            .Where(r => r.GroupName != null)
            .Where(r => isSubgroupSubject
                ? IsSubgroupName(r.GroupName!)
                : IsCombinedGroupName(r.GroupName!))
            .GroupBy(r => r.GroupName!)
            .Select(g =>
            {
                var metrics = g
                    .GroupBy(k => k.StatisticName.Replace($"{subject}: ", ""))
                    .ToDictionary(
                        mg => mg.Key,
                        mg => mg.First().Value);

                return new SubjectGroupRow(
                    Group: g.Key,
                    ResponsesCount: CountResponsesForSubject(responses, subject, g.Key),
                    NumericMetrics: metrics,
                    TextMetrics: new Dictionary<string, string?>());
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
            ResponsesCount: CountResponsesForSubject(responses, subject, null),
            NumericMetrics: totalMetrics,
            TextMetrics: new Dictionary<string, string?>());

        return new SubjectTable(headers, groupRows, totalRow);
    }

    private int CountResponsesForSubject(
        IReadOnlyList<StudentResponse> responses,
        string subject,
        string? groupFilter)
    {
        return responses.Count(r =>
            MatchesGroup(r, groupFilter) &&
            r.Subjects.TryGetValue(subject, out var subjectData) &&
            subjectData.Answers.Any(a => !string.IsNullOrWhiteSpace(a.RawValue)));
    }

    private int CountResponsesForGroup(
        IReadOnlyList<StudentResponse> responses,
        string groupFilter)
    {
        return responses.Count(r =>
            MatchesGroup(r, groupFilter) &&
            r.Subjects.Values.Any(s => s.Answers.Any(a => !string.IsNullOrWhiteSpace(a.RawValue))));
    }

    private bool MatchesGroup(StudentResponse response, string? groupFilter)
    {
        var patterns = ExpandGroupPatterns(groupFilter).ToList();
        if (patterns.Count == 0)
            return true;

        if (StudentGroup.TryParse(response.Group, out var parsed))
            return patterns.Any(p => parsed.MatchesFilter(p));

        return patterns.Any(p => response.Group.Contains(p, StringComparison.OrdinalIgnoreCase));
    }

    private IEnumerable<string> ExpandGroupPatterns(string? groupFilter)
    {
        if (string.IsNullOrWhiteSpace(groupFilter))
            return Enumerable.Empty<string>();

        if (_groupsMap.TryGetValue(groupFilter, out var subgroups))
            return subgroups;

        return groupFilter.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}