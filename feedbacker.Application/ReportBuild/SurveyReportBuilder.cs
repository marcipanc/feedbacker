using feedbacker.Application.StatiscicsFilter;
using feedbacker.Domain;
using feedbacker.Domain.Statistics;

namespace feedbacker.Application;

public class SurveyReportBuilder : ISurveyReportBuilder
{
    private readonly SurveyResponseNormalizer _normalizer = new();
    private readonly SurveyGroups _groups = new();
    private readonly GlobalMetricsSectionBuilder _globalMetricsBuilder = new();
    private readonly SummarySectionBuilder _summaryBuilder;
    private readonly SubjectSectionsBuilder _subjectSectionsBuilder;

    public SurveyReportBuilder()
    {
        _summaryBuilder = new SummarySectionBuilder(_groups);
        _subjectSectionsBuilder = new SubjectSectionsBuilder(_groups);
    }

    public SurveyReport Build(IReadOnlyList<StudentResponse> responses)
    {
        ArgumentNullException.ThrowIfNull(responses);
        
        var normalizedResponses = _normalizer.Normalize(responses);
        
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

        var nps = _globalMetricsBuilder.BuildNpsSection(normalizedResponses, metricResults);
        var bestCourses = _globalMetricsBuilder.BuildBestCourses(metricResults);
        var subjectSections = _subjectSectionsBuilder.Build(normalizedResponses, metricResults, commentResults);
        var summary = _summaryBuilder.Build(normalizedResponses, metricResults, bestCourses);

        var generalCommentsItems = commentResults
            .Where(c => string.Equals(c.SubjectName, "General", StringComparison.OrdinalIgnoreCase) &&
                        !string.IsNullOrWhiteSpace(c.Text))
            .GroupBy(c => (c.GroupName, c.Text))
            .Select(g => new GeneralComment(g.Key.GroupName, g.Key.Text))
            .ToList();
        var generalComments = new GeneralCommentsSection(generalCommentsItems);

        return new SurveyReport(info, summary, subjectSections, generalComments, nps);
    }
}
