using feedbacker.Application;
using feedbacker.Server.Reports;
using Microsoft.AspNetCore.Mvc;

namespace feedbacker.Server.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController(
    IStatisticsProcessor statisticsProcessor,
    IUserRepository users,
    IReportIoFactory ioFactory,
    ILogger<ReportsController> logger) : ControllerBase
{
    private const string XlsxContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private const string UserIdHeader = "X-User-Id";

    [HttpPost]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<ActionResult<UploadResult>> Upload(IFormFile file, CancellationToken cancellationToken)
    {
        var (error, userId) = await ResolveUserAsync(cancellationToken);
        if (error is not null)
            return error;

        if (file is null || file.Length == 0)
        {
            return BadRequest(new { message = "File is empty or missing." });
        }

        await using var input = file.OpenReadStream();
        var reader = ioFactory.CreateReader(file.FileName, input);

        var result = await statisticsProcessor.ProcessAsync(userId, reader, cancellationToken);

        logger.LogInformation("Processed {FileName} ({Size} bytes)", file.FileName, file.Length);

        return Ok(result);
    }

    [HttpGet("{reportId:guid}/export")]
    public async Task<IActionResult> Export(Guid reportId, CancellationToken cancellationToken)
    {
        var (error, userId) = await ResolveUserAsync(cancellationToken);
        if (error is not null)
            return error;

        var output = new MemoryStream();
        var fileName = $"report-{reportId}-statistics.xlsx";

        var exporter = ioFactory.CreateExporter(fileName, output);

        await statisticsProcessor.LoadAsync(new ReportId(reportId), userId, exporter, cancellationToken);

        output.Position = 0;

        logger.LogInformation("Exported {FileName} ({Size} bytes)", fileName, output.Length);

        return File(output, XlsxContentType, fileName);
    }

    private async Task<(ActionResult? Error, UserId UserId)> ResolveUserAsync(CancellationToken cancellationToken)
    {
        if (!Request.Headers.TryGetValue(UserIdHeader, out var rawValues))
            return (Unauthorized(new { message = $"Missing {UserIdHeader} header." }), UserId.Empty());

        if (!Guid.TryParse(rawValues, out var value) || value == Guid.Empty)
            return (Unauthorized(new { message = $"{UserIdHeader} header must be a valid user id." }), UserId.Empty());

        var userId = new UserId(value);

        if (!await users.ExistsAsync(userId, cancellationToken))
            return (Unauthorized(new { message = "Unknown user id." }), UserId.Empty());

        return (null, userId);
    }
}
