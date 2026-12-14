using feedbacker.Application;
using feedbacker.Server.Reports;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace feedbacker.Server.Middleware;

public class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    private const string ProblemType = "about:blank";
    
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException
            && httpContext.RequestAborted.IsCancellationRequested)
        {
            logger.LogDebug("Request cancelled by the client. TraceID: {TraceId}", httpContext.TraceIdentifier);
            if (!httpContext.Response.HasStarted)
                httpContext.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
            return true;
        }
        
        var (statusCode, title) = MapException(exception);
        httpContext.Response.StatusCode = statusCode;
        
        if (statusCode >= StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Unhandled exception. TraceID: {TraceId}", httpContext.TraceIdentifier);
        else
            logger.LogWarning("Request failed with {StatusCode} ({ExceptionType}): {Message}. TraceID: {TraceId}",
                statusCode, exception.GetType().Name, exception.Message, httpContext.TraceIdentifier);
            
        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Type = ProblemType,
            Instance = $"{httpContext.Request.Method} {httpContext.Request.Path}",
            Detail = GetSafeErrorMessage(exception, httpContext),
        };

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problemDetails
        });
    }

    private static (int Status, string Title) MapException(Exception exception) => exception switch
    {
        RequestValidationException or UnsupportedFileFormatException 
            => (StatusCodes.Status400BadRequest, "Bad Request"),
        InvalidReportFileException 
            => (StatusCodes.Status422UnprocessableEntity, "Unprocessable report file"),
        ReportNotFoundException 
            => (StatusCodes.Status404NotFound, "Not Found"),
        UsernameTakenException 
            => (StatusCodes.Status409Conflict, "Conflict"), 
        BadHttpRequestException { StatusCode: StatusCodes.Status413PayloadTooLarge } 
            => (StatusCodes.Status413PayloadTooLarge, "Payload Too Large"),
        BadHttpRequestException 
            => (StatusCodes.Status400BadRequest, "Bad Request"),
        _ => (StatusCodes.Status500InternalServerError, "Internal Server Error")
    };


    private static string? GetSafeErrorMessage(Exception exception, HttpContext context)
    {
        var env = context.RequestServices.GetRequiredService<IHostEnvironment>();
        if (env.IsDevelopment())
            return exception.Message;
        return exception is AppException or BadHttpRequestException 
            ? exception.Message
            : null;
    }
}