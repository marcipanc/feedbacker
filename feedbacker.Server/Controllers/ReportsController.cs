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

    // Заглушка: принимает multipart/form-data, прогоняет поток через Application и отдаёт флаг.
    // Когда появятся парсер/форматер в Infrastructure, этот контроллер заменит полноценный API. 
    [HttpPost]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<IActionResult> Create(IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new { message = "File is empty or missing." });
        }

        await using var input = file.OpenReadStream();

        var output = new MemoryStream();

        var reader = ioFactory.CreateReader(file.FileName, input);
        var exporter = ioFactory.CreateExporter(file.FileName, output);

        await statisticsProcessor.ProcessAsync(reader, exporter, cancellationToken);

        logger.LogInformation(
            "Stub pipeline for {FileName}: {InputSize} bytes -> {OutputSize} bytes",
            file.FileName,
            file.Length,
            output.Length);

        output.Position = 0;
        var outputName = $"{Path.GetFileNameWithoutExtension(file.FileName)}-statistics.xlsx";
        return File(output, XlsxContentType, outputName);
    }
}