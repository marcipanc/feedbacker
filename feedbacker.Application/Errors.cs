namespace feedbacker.Application;

public abstract class AppException(string message, Exception? innerException = null)
    : Exception(message, innerException);

public class RequestValidationException(string message) : AppException(message);

public class InvalidReportFileException(string message, Exception? innerException = null)
    : AppException(message, innerException);

public class ReportNotFoundException(ReportId reportId)
    : AppException($"Report {reportId.Value} not found.");

public class UsernameTakenException(string username)
    : AppException($"Username '{username}' is already taken.");