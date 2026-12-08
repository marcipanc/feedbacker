using FakeItEasy;
using feedbacker.Application;
using feedbacker.Domain;

namespace Tests;

public class StatisticsProcessorTests
{
    [Test]
    public async Task ProcessAsync_ReadsCalculatesExports()
    {
        var rawData = A.Fake<StudentResponse>();
        var result = A.Fake<StatisticResult>();

        var reader = A.Fake<IDataReader>();
        A.CallTo(() => reader.ReadAsync(A<CancellationToken>._)).Returns(rawData);

        var calculator = A.Fake<IStatisticsCalculator>();
        A.CallTo(() => calculator.Calculate(rawData)).Returns(result);

        var exporter = A.Fake<IDataExporter>();

        var processor = new StatisticsProcessor(calculator, reader, exporter);

        await processor.ProcessAsync(reader, exporter, CancellationToken.None);

        A.CallTo(() => reader.ReadAsync(CancellationToken.None))
            .MustHaveHappenedOnceExactly()
            .Then(A.CallTo(() => calculator.Calculate(rawData))
                .MustHaveHappenedOnceExactly())
            .Then(A.CallTo(() => exporter.ExportAsync(result, CancellationToken.None))
                .MustHaveHappenedOnceExactly());
    }

    private static IEnumerable<Exception> Exceptions()
    {
        yield return new Exception("boom");
        yield return new IOException("io failure");
        yield return new AggregateException("agg", new InvalidOperationException());
    }
    
    [Test]
    [TestCaseSource(nameof(Exceptions))]    
    public void ProcessAsync_WhenReaderThrowsException_PropagatesException(Exception expected)
    {
        var reader = A.Fake<IDataReader>();
        A.CallTo(() => reader.ReadAsync(A<CancellationToken>._))
            .ThrowsAsync(expected); 

        var calculator = A.Fake<IStatisticsCalculator>();
        var exporter = A.Fake<IDataExporter>();
        var processor = new StatisticsProcessor(calculator, reader, exporter); 
        
        var ex = Assert.ThrowsAsync(Is.TypeOf(expected.GetType()), async () => 
            await processor.ProcessAsync(reader, exporter, CancellationToken.None));
        
        Assert.That(ex, Is.SameAs(expected));
    }
    
    [Test]
    [TestCaseSource(nameof(Exceptions))]    
    public void ProcessAsync_WhenCalculatorThrowsException_PropagatesException(Exception expected)
    {
        var rawData = A.Fake<StudentResponse>();
        var reader = A.Fake<IDataReader>();
        A.CallTo(() => reader.ReadAsync(A<CancellationToken>._))
            .Returns(rawData);
        
        var calculator = A.Fake<IStatisticsCalculator>();
        A.CallTo(() => calculator.Calculate(rawData))
            .Throws(expected); 
        
        var exporter = A.Fake<IDataExporter>();
        var processor = new StatisticsProcessor(calculator, reader, exporter); 
        
        var ex = Assert.ThrowsAsync(Is.TypeOf(expected.GetType()), async () => 
            await processor.ProcessAsync(reader, exporter, CancellationToken.None));
        
        Assert.That(ex, Is.SameAs(expected));
    }
    
    [Test]
    [TestCaseSource(nameof(Exceptions))]
    public void ProcessAsync_WhenExporterThrowsException_PropagatesException(Exception expected)
    {
        var rawData = A.Fake<StudentResponse>();
        var reader = A.Fake<IDataReader>();
        A.CallTo(() => reader.ReadAsync(A<CancellationToken>._))
            .Returns(rawData);
        
        var result = A.Fake<StatisticResult>();
        var calculator = A.Fake<IStatisticsCalculator>();
        A.CallTo(() => calculator.Calculate(rawData))
            .Returns(result);
        
        var exporter = A.Fake<IDataExporter>();
        A.CallTo(() => exporter.ExportAsync(result, CancellationToken.None))
            .ThrowsAsync(expected);
        
        var processor = new StatisticsProcessor(calculator, reader, exporter); 
        
        var ex = Assert.ThrowsAsync(Is.TypeOf(expected.GetType()), async () => 
            await processor.ProcessAsync(reader, exporter, CancellationToken.None));
        
        Assert.That(ex, Is.SameAs(expected));
    }   
}