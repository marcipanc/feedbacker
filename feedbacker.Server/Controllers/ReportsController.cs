using feedbacker.Application;
using Microsoft.AspNetCore.Mvc;

namespace feedbacker.Server.Controllers;

// Заглушка: принимает multipart/form-data, прогоняет поток через Application и отдаёт флаг.
// Когда появятся парсер/форматер в Infrastructure, этот контроллер заменит полноценный API.
[ApiController]
[Route("api/reports")]
public class ReportsController(
    IStatisticsProcessor statisticsProcessor,
    ILogger<ReportsController> logger) : ControllerBase
{
    [HttpPost]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<IActionResult> Create(IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new { message = "File is empty or missing." });
        }

        await using var fileStream = file.OpenReadStream();
        var uploadResult = await statisticsProcessor.ProcessAsync(fileStream, file.FileName, cancellationToken);

        logger.LogInformation(
            "Stub pipeline received {FileName} ({SizeBytes} bytes)",
            uploadResult.FileName,
            uploadResult.SizeBytes);

        return Ok(uploadResult);
    }
}
