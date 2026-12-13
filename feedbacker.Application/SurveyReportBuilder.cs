using feedbacker.Domain;
using feedbacker.Domain.Statistics;
using feedbacker.Application.StatiscicsFilter;
namespace feedbacker.Application;

public class SurveyReportBuilder : ISurveyReportBuilder
{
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
        var metricsBuilder = new SurveyMetricsBuilder();
        var metricTasks = metricsBuilder.BuildTasks(responses);

        var commentsBuilder = new CommentTaskBuilder();
        var commentTasks = commentsBuilder.BuildTasks(responses);
        var statsRunner = new SurveyStatisticsRunner();
        var metricResults = statsRunner.CalculateAll(responses, metricTasks);

        var commentsRunner = new CommentCollectorAll();
        var commentResults = commentsRunner.CollectAll(responses, commentTasks);
        var info = new ReportInfo(
            Semester: "3 семестр 2025-2026",
            TotalResponses: responses.Count,
            ScaleMin: 0,
            ScaleMax: 4
        );

        var nps = BuildNpsSection(responses, metricResults);
        var bestCourses = BuildBestCourses(metricResults);
        var subjectSections = BuildSubjectSections(responses, metricResults, commentResults);
        var summary = BuildSummarySection(metricResults, bestCourses);

        var generalCommentsItems = commentResults
            .Where(c => string.IsNullOrEmpty(c.SubjectName) || c.SubjectName == "General")
            .Select(c => new GeneralComment(c.GroupName, c.Text)) 
            .ToList();
        var generalComments = new GeneralCommentsSection(generalCommentsItems);

        return new SurveyReport(info, summary, subjectSections, generalComments, nps);
    }

    private NpsSection BuildNpsSection(IReadOnlyList<StudentResponse> responses, IReadOnlyList<StatisticResult> metricResults)
    {
        var npsResult = metricResults.FirstOrDefault(r => r.StatisticName == "NPS");
        
        var npsQuestion = responses
            .SelectMany(r => r.Subjects.Values)
            .SelectMany(s => s.Answers)
            .FirstOrDefault(a => a.QuestionTitle != null && a.QuestionTitle.Contains("Какова вероятн", StringComparison.OrdinalIgnoreCase))?.QuestionTitle 
            ?? "Вопрос NPS";

        var distribution = new int[11];
        foreach (var student in responses)
        {
            var answer = student.Subjects.Values.SelectMany(s => s.Answers)
                .FirstOrDefault(a => a.QuestionTitle == npsQuestion);
            
            if (answer?.RawValue != null && int.TryParse(answer.RawValue, out var score) && score >= 0 && score <= 10)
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
            .Where(r => r.StatisticName.StartsWith("Лучший курс: "))
            .Select(r => new BestCourseRow(
                Subject: r.StatisticName.Substring("Лучший курс: ".Length),
                Votes: r.ResponsesCount,
                Percent: r.Value ?? 0
            ))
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
            var subjectMetrics = metricResults.Where(r => r.SubjectName == subject).ToList();
            if (!subjectMetrics.Any()) continue;

            var mainTable = BuildTable(subject, subjectMetrics);

            var subjectComments = commentResults
                .Where(c => c.SubjectName == subject)
                .Select(c => new SubjectComment(
                    Group: c.GroupName, 
                    Text: c.Text,
                    ExtraInfo: new Dictionary<string, string?>() 
                ))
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
    private SummarySection BuildSummarySection(IReadOnlyList<StatisticResult> metricResults, List<BestCourseRow> bestCourses)
    {
        var subjectSummaryRows = metricResults
            .Where(r => r.SubjectName != null && r.GroupName == null) 
            .GroupBy(r => r.SubjectName!)
            .Select(g => {
                var bestCourse = bestCourses.FirstOrDefault(b => b.Subject == g.Key);
                var scores = g.ToDictionary(
                    k => k.StatisticName.Replace($"{g.Key}: ", ""), 
                    v => v.Value
                );

                return new SubjectSummaryRow(
                    Subject: g.Key!,
                    BestCourseVotes: bestCourse?.Votes ?? 0,
                    BestCoursePercent: bestCourse?.Percent ?? 0,
                    Scores: scores
                );
            }).ToList();

        var groupScoresRows = metricResults
            .Where(r => r.SubjectName != null && r.GroupName != null) 
            .GroupBy(r => r.GroupName!)
            .Select(g => new GroupScoresRow(
                Group: g.Key,
                ResponsesCount: g.Max(x => x.ResponsesCount), 
                ScoreBySubject: g.ToDictionary(
                    k => k.SubjectName!,
                    v => v.Value
                )
            )).ToList();

        var streamTotalResults = metricResults.Where(r => r.SubjectName != null && r.GroupName == null).ToList();
        var streamTotal = new GroupScoresRow(
            Group: "Весь поток",
            ResponsesCount: streamTotalResults.FirstOrDefault()?.ResponsesCount ?? 0,
            ScoreBySubject: streamTotalResults.ToDictionary(
                k => k.SubjectName!,
                v => v.Value
            )
        );

        return new SummarySection(subjectSummaryRows, groupScoresRows, streamTotal, bestCourses);
    }
    
    private SubjectTable BuildTable(string subject, List<StatisticResult> subjectResults)
    {
        var headers = subjectResults
            .Select(r => r.StatisticName.Replace($"{subject}: ", ""))
            .Distinct()
            .ToList();

        var groupRows = subjectResults
            .Where(r => r.GroupName != null)
            .GroupBy(r => r.GroupName!)
            .Select(g => {
                var metrics = g.ToDictionary(
                    k => k.StatisticName.Replace($"{subject}: ", ""),
                    v => v.Value
                );
                
                return new SubjectGroupRow(
                    Group: g.Key,
                    ResponsesCount: g.Max(x => x.ResponsesCount), 
                    NumericMetrics: metrics,
                    TextMetrics: new Dictionary<string, string?>() 
                );
            }).ToList();

        var totalResults = subjectResults.Where(r => r.GroupName == null).ToList();
        var totalMetrics = totalResults.ToDictionary(
            k => k.StatisticName.Replace($"{subject}: ", ""),
            v => v.Value
        );

        var totalRow = new SubjectGroupRow(
            Group: "Всего",
            ResponsesCount: totalResults.FirstOrDefault()?.ResponsesCount ?? 0,
            NumericMetrics: totalMetrics,
            TextMetrics: new Dictionary<string, string?>()
        );

        return new SubjectTable(headers, groupRows, totalRow);
    }
}