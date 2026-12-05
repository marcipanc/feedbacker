namespace feedbacker.Application;

public class StatisticsProcessor : IStatisticsProcessor
{
    private static readonly string[] SupportedExtensions = [".csv", ".xlsx"];

    public async Task<UploadResult> ProcessAsync(Stream fileStream, string fileName, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(fileStream);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        var extension = Path.GetExtension(fileName);
        if (!SupportedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                $"Unsupported file type '{extension}'. Expected .csv or .xlsx.",
                nameof(fileName));
        }

        var sizeBytes = await ReadSizeAsync(fileStream, ct);
        if (sizeBytes == 0)
        {
            throw new ArgumentException("File is empty.", nameof(fileStream));
        }

        return new UploadResult(fileName, sizeBytes, "File passed through the Application stub pipeline.");
    }

    private static async Task<long> ReadSizeAsync(Stream fileStream, CancellationToken ct)
    {
        var buffer = new byte[81920];
        long sizeBytes = 0;
        int bytesRead;
        while ((bytesRead = await fileStream.ReadAsync(buffer, ct)) > 0)
        {
            sizeBytes += bytesRead;
        }

        return sizeBytes;
    }
}
