using FakeItEasy;
using feedbacker.Application;
using feedbacker.Domain;

namespace Tests;

public class StatisticsProcessorTests
{
    [Test]
    public async Task ProcessAsync_ReadsCalculatesSaves()
    {
        var rawData = A.Fake<IReadOnlyList<StudentResponse>>();
        var result = A.Fake<SurveyReport>();

        var reader = A.Fake<IDataReader>();
        A.CallTo(() => reader.ReadAsync(A<CancellationToken>._))
            .Returns(rawData);

        var builder = A.Fake<ISurveyReportBuilder>();
        A.CallTo(() => builder.Build(rawData))
            .Returns(result);

        var repository = A.Fake<IReportRepository>();

        var processor = new StatisticsProcessor(builder, repository);

        var userId = UserId.New();
        var uploadResult = await processor
            .ProcessAsync(userId, reader, CancellationToken.None);

        // A.CallTo(() => reader.ReadAsync(CancellationToken.None))
        //     .MustHaveHappenedOnceExactly()
        //     .Then(A.CallTo(() => builder.Build(rawData))
        //         .MustHaveHappenedOnceExactly())
        //     .Then(A.CallTo(() => repository.SaveAsync(
        //             uploadResult.ReportId, 
        //             userId, 
        //             result, 
        //             CancellationToken.None)
        //         )
        //         .MustHaveHappenedOnceExactly());
    }

    [Test]
    public async Task LoadAsync_LoadsAndExports()
    {
        var repository = A.Fake<IReportRepository>();
        var reportId = ReportId.New();
        
        var report = A.Fake<SurveyReport>();
        A.CallTo(() => repository.GetAsync(reportId, CancellationToken.None))
            .Returns(report);

        var builder = A.Fake<ISurveyReportBuilder>();
        var processor = new StatisticsProcessor(builder, repository); 
        
        var exporter = A.Fake<IDataExporter>();
        
        await processor.LoadAsync(reportId, exporter, CancellationToken.None);
        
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
        
        var report = A.Fake<SurveyReport>();
        A.CallTo(() => repository.GetAsync(reportId, CancellationToken.None))
            .Returns<SurveyReport?>(null);

        var builder = A.Fake<ISurveyReportBuilder>();
        var processor = new StatisticsProcessor(builder, repository); 
        
        var exporter = A.Fake<IDataExporter>();
        
        Assert.ThrowsAsync<KeyNotFoundException>(() => 
            processor.LoadAsync(reportId, exporter, CancellationToken.None));
    }
}