namespace feedbacker.Application;

public abstract class AppException : Exception
{
    protected AppException() { }

    protected AppException(string message) : base(message) { }

    protected AppException(string message, Exception innerException) 
        : base(message, innerException) { }
}

public sealed class RequestValidationException : AppException
{
    public RequestValidationException() { }
    public RequestValidationException(string message) : base(message) { }
    public RequestValidationException(string message, Exception innerException) 
        : base(message, innerException) { }
}

public sealed class InvalidReportFileException : AppException
{
    public InvalidReportFileException() { }
    public InvalidReportFileException(string message) : base(message) { }
    public InvalidReportFileException(string message, Exception innerException) 
        : base(message, innerException) { }
}

public sealed class ReportNotFoundException : AppException
{
    public ReportNotFoundException() { }
    public ReportNotFoundException(string message) : base(message) { }
    public ReportNotFoundException(string message, Exception innerException) 
        : base(message, innerException) { }
}

public sealed class UsernameTakenException : AppException
{
    public UsernameTakenException() { }
    public UsernameTakenException(string message) : base(message) { }
    public UsernameTakenException(string message, Exception innerException) 
        : base(message, innerException) { }
}