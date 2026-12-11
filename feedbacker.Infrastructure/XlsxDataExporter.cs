using ClosedXML.Excel;
using feedbacker.Application;

namespace feedbacker.Infrastructure;

public class XlsxDataExporter(Stream stream) : IDataExporter
{
    private readonly Stream _outputStream = stream ?? throw new ArgumentNullException(nameof(stream));

    public Task ExportAsync(SurveyReport report, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(report);
        ct.ThrowIfCancellationRequested();

        WriteReport(report, ct);
        return Task.CompletedTask;
    }

    private void WriteReport(SurveyReport report, CancellationToken ct)
    {
        try
        {
            using var workbook = new XLWorkbook();

            ct.ThrowIfCancellationRequested();
            SummarySheetBuilder.Build(workbook.Worksheets.Add(XlsxFormatting.SummarySheetName), report);

            foreach (var subject in report.Subjects)
            {
                ct.ThrowIfCancellationRequested();
                var safeSheetName = XlsxFormatting.SanitizeSheetName(subject.Subject);
                SubjectSheetBuilder.Build(workbook.Worksheets.Add(safeSheetName), subject);
            }

            ct.ThrowIfCancellationRequested();
            GeneralCommentsSheetBuilder.Build(
                workbook.Worksheets.Add(XlsxFormatting.GeneralCommentsSheetName),
                report.GeneralComments);

            ct.ThrowIfCancellationRequested();
            NpsSheetBuilder.Build(workbook.Worksheets.Add(XlsxFormatting.NpsSheetName), report.Nps);

            workbook.SaveAs(_outputStream);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException)
        {
            throw new InvalidDataException($"Не удалось сформировать Excel-отчёт: {ex.Message}", ex);
        }
    }
}