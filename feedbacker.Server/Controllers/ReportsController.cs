using feedbacker.Application;
using feedbacker.Server.Reports;
using Microsoft.AspNetCore.Mvc;

namespace feedbacker.Server.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController(
    IStatisticsProcessor statisticsProcessor,
    IReportIoFactory ioFactory,
    ILogger<ReportsController> logger) : ControllerBase
{
    private const string XlsxContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpPost]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<ActionResult<UploadResult>> Upload(IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new { message = "File is empty or missing." });
        }

        var userId = UserId.Empty(); // Пока что пустой айдишник

        await using var input = file.OpenReadStream();
        var reader = ioFactory.CreateReader(file.FileName, input);

        var result = await statisticsProcessor.ProcessAsync(userId, reader, cancellationToken);

        logger.LogInformation("Processed {FileName} ({Size} bytes)", file.FileName, file.Length);

        return Ok(result);
    }

    [HttpGet("{reportId:guid}/export")]
    public async Task<IActionResult> Export(Guid reportId, CancellationToken cancellationToken)
    {
        var output = new MemoryStream();
        var fileName = $"report-{reportId}-statistics.xlsx";

        var exporter = ioFactory.CreateExporter(fileName, output);

        await statisticsProcessor.LoadAsync(new ReportId(reportId), exporter, cancellationToken);

        output.Position = 0;
        
        logger.LogInformation("Exported {FileName} ({Size} bytes)", fileName, output.Length);
        
        return File(output, XlsxContentType, fileName);
    }
}