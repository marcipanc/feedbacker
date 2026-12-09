namespace feedbacker.Application;
public record UploadResult(Guid ReportId, long ProcessedRows, string Status);
public record LoadResult(Guid ReportId, long ProcessedRows, string Status);
