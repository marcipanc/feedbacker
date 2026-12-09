namespace feedbacker.Application;
public sealed record UploadResult(Guid ReportId, long ProcessedRows, string Status);
public sealed record LoadResult(Guid ReportId, long ProcessedRows, string Status);
