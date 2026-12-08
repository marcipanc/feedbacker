using feedbacker.Server.Reports;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace feedbacker.Server.Middleware;

public class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        logger.LogError(exception, "Unhandled exception occured. TraceID: {TraceId}",
            httpContext.TraceIdentifier);
        
        var (statusCode, title) = MapException(exception);
        httpContext.Response.StatusCode = statusCode;

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Type = GetProblemType(statusCode),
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
        ArgumentException or BadHttpRequestException => (StatusCodes.Status400BadRequest, "Bad Request"),
        KeyNotFoundException => (StatusCodes.Status404NotFound, "Not Found"),
        InvalidOperationException => (StatusCodes.Status409Conflict, "Conflict"),
        UnsupportedFileFormatException => (StatusCodes.Status400BadRequest, "Unsupported file format"),
        _ => (StatusCodes.Status500InternalServerError, "Internal Server Error")
    };

    private static string GetProblemType(int statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => "about:blank",
        StatusCodes.Status403Forbidden => "about:blank",
        StatusCodes.Status404NotFound => "about:blank",
        StatusCodes.Status405MethodNotAllowed => "about:blank",
        StatusCodes.Status409Conflict => "about:blank",
        StatusCodes.Status422UnprocessableEntity => "about:blank",
        StatusCodes.Status500InternalServerError => "about:blank",
        StatusCodes.Status503ServiceUnavailable => "about:blank",
    
        _ => "about:blank"
    };


    private static string? GetSafeErrorMessage(Exception exception, HttpContext context)
    {
        var env = context.RequestServices.GetRequiredService<IHostEnvironment>();
        if (env.IsDevelopment())
            return exception.Message;
        return exception is ArgumentException or KeyNotFoundException
            or InvalidOperationException or UnsupportedFileFormatException
            ? exception.Message
            : null;
    }
}