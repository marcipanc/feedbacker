namespace feedbacker.Application;
public record UploadResult(ReportId ReportId, long ProcessedRows, string Status);
public record LoadResult(ReportId ReportId, long ProcessedRows, string Status);
