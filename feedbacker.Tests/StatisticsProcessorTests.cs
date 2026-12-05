using System.Text;
using feedbacker.Application;

namespace Tests;

public class StatisticsProcessorTests
{
    [Test]
    public async Task ProcessAsync_WithCsvFile_ReadsStreamAndReturnsReceipt()
    {
        var payload = Encoding.UTF8.GetBytes("group;score\nФТ-101-1;4");
        await using var fileStream = new MemoryStream(payload);
        var processor = new StatisticsProcessor();

        var result = await processor.ProcessAsync(fileStream, "survey.csv");

        Assert.Multiple(() =>
        {
            Assert.That(result.FileName, Is.EqualTo("survey.csv"));
            Assert.That(result.SizeBytes, Is.EqualTo(payload.Length));
            Assert.That(result.Message, Is.Not.Empty);
        });
    }

    [Test]
    public async Task ProcessAsync_WithXlsxFile_IgnoresExtensionCase()
    {
        var payload = new byte[] { 0x50, 0x4B, 0x03, 0x04 };
        await using var fileStream = new MemoryStream(payload);
        var processor = new StatisticsProcessor();

        var result = await processor.ProcessAsync(fileStream, "Survey.XLSX");

        Assert.That(result.SizeBytes, Is.EqualTo(payload.Length));
    }

    [TestCase("notes.txt")]
    [TestCase("survey.xls")]
    [TestCase("survey")]
    public void ProcessAsync_WithUnsupportedExtension_ThrowsArgumentException(string fileName)
    {
        var processor = new StatisticsProcessor();
        using var fileStream = new MemoryStream(new byte[] { 1, 2, 3 });

        Assert.ThrowsAsync<ArgumentException>(async () =>
            await processor.ProcessAsync(fileStream, fileName));
    }

    [Test]
    public void ProcessAsync_WithEmptyStream_ThrowsArgumentException()
    {
        var processor = new StatisticsProcessor();
        using var fileStream = new MemoryStream();

        Assert.ThrowsAsync<ArgumentException>(async () =>
            await processor.ProcessAsync(fileStream, "survey.csv"));
    }

    [Test]
    public void ProcessAsync_WithNullStream_ThrowsArgumentNullException()
    {
        var processor = new StatisticsProcessor();

        Assert.ThrowsAsync<ArgumentNullException>(async () =>
            await processor.ProcessAsync(null!, "survey.csv"));
    }

    [Test]
    public void ProcessAsync_WhenStreamThrows_PropagatesException()
    {
        var expected = new IOException("broken pipe");
        using var brokenStream = new BrokenReadStream(expected);
        var processor = new StatisticsProcessor();

        var ex = Assert.ThrowsAsync<IOException>(async () =>
            await processor.ProcessAsync(brokenStream, "survey.csv"));

        Assert.That(ex, Is.SameAs(expected));
    }

    private sealed class BrokenReadStream(Exception expectedException) : Stream
    {
        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count) => throw expectedException;

        public override int Read(Span<byte> buffer) => throw expectedException;

        public override Task<int> ReadAsync(
            byte[] buffer,
            int offset,
            int count,
            CancellationToken cancellationToken) => Task.FromException<int>(expectedException);

        public override ValueTask<int> ReadAsync(
            Memory<byte> buffer,
            CancellationToken cancellationToken = default) => ValueTask.FromException<int>(expectedException);

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
