using FakeItEasy;
using feedbacker.Application;
using feedbacker.Domain;
using feedbacker.Domain.Statistics;

namespace Tests;

public class StatisticsProcessorTests
{
    [Test]
    public async Task ProcessAsync_ReadsCalculatesSaves()
    {
        var rawData = A.Fake<IReadOnlyList<StudentResponse>>();
        var result = CreateSurveyReport(totalResponses: 10);

        var reader = A.Fake<IDataReader>();
        A.CallTo(() => reader.ReadAsync(A<CancellationToken>._))
            .Returns(rawData);

        var builder = A.Fake<ISurveyReportBuilder>();
        A.CallTo(() => builder.Build(rawData,
                A<IEnumerable<MetricCalculationTask>>._, A<IEnumerable<CommentTask>>._))
            .Returns(result);

        var repository = A.Fake<IReportRepository>();

        var processor = new StatisticsProcessor(builder, repository);

        var userId = UserId.New();
        var uploadResult = await processor
            .ProcessAsync(userId, reader, CancellationToken.None);

        Assert.That(uploadResult.ProcessedRows, Is.EqualTo(10));
        A.CallTo(() => reader.ReadAsync(CancellationToken.None))
            .MustHaveHappenedOnceExactly()
            .Then(A.CallTo(() => builder.Build(rawData,
                    A<IEnumerable<MetricCalculationTask>>._, A<IEnumerable<CommentTask>>._))
                .MustHaveHappenedOnceExactly())
            .Then(A.CallTo(() => repository.SaveAsync(
                    new ReportId(uploadResult.ReportId),
                    userId,
                    result,
                    CancellationToken.None)
                )
                .MustHaveHappenedOnceExactly());
    }

    [Test]
    public async Task LoadAsync_LoadsAndExports()
    {
        var repository = A.Fake<IReportRepository>();
        var reportId = ReportId.New();

        var report = CreateSurveyReport(totalResponses: 25);
        A.CallTo(() => repository.GetAsync(reportId, CancellationToken.None))
            .Returns(report);

        var builder = A.Fake<ISurveyReportBuilder>();
        var processor = new StatisticsProcessor(builder, repository);

        var exporter = A.Fake<IDataExporter>();

        var loadResult = await processor.LoadAsync(reportId, exporter, CancellationToken.None);

        Assert.That(loadResult.ProcessedRows, Is.EqualTo(25));
        A.CallTo(() => repository.GetAsync(reportId, CancellationToken.None))
            .MustHaveHappenedOnceExactly()
            .Then(A.CallTo(() => exporter.ExportAsync(report, CancellationToken.None))
                .MustHaveHappenedOnceExactly());
    }

    [Test]
    public void LoadAsync_ThrowsException_WhenReportIsNull()
    {
        var repository = A.Fake<IReportRepository>();
        var reportId = ReportId.New();

        A.CallTo(() => repository.GetAsync(reportId, CancellationToken.None))
            .Returns<SurveyReport?>(null);

        var builder = A.Fake<ISurveyReportBuilder>();
        var processor = new StatisticsProcessor(builder, repository);

        var exporter = A.Fake<IDataExporter>();

        Assert.ThrowsAsync<KeyNotFoundException>(() =>
            processor.LoadAsync(reportId, exporter, CancellationToken.None));
    }

    private static SurveyReport CreateSurveyReport(int totalResponses) =>
        new(
            Info: new ReportInfo("1 семестр", totalResponses, 0, 4),
            Summary: new SummarySection(
                Subjects: [],
                PractitionerByGroup: [],
                StreamTotal: new GroupScoresRow("Весь поток", totalResponses, new Dictionary<string, double?>()),
                BestCourses: []),
            Subjects: [],
            GeneralComments: new GeneralCommentsSection([]),
            Nps: new NpsSection("NPS", totalResponses, [], null));
}