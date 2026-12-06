using System.Globalization;
using ClosedXML.Excel;
using feedbacker.Application;

namespace feedbacker.Infrastructure;

public sealed class ClosedXmlReportExporter : IDataExporter
{
    private readonly Stream _outputStream;
    private readonly SurveyStatisticsData _statisticsData;

    public ClosedXmlReportExporter(
        Stream outputStream,
        SurveyStatisticsData statisticsData)
    {
        ArgumentNullException.ThrowIfNull(outputStream);
        ArgumentNullException.ThrowIfNull(statisticsData);

        if (!outputStream.CanWrite)
        {
            throw new SurveyParsingException("Поток вывода недоступен для записи.");
        }

        _outputStream = outputStream;
        _statisticsData = statisticsData;
    }

    public async Task ExportAsync(IStatisticsResult result, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(result);
        ct.ThrowIfCancellationRequested();

        await Task.Run(() => WriteWorkbook(result, ct), ct);
    }

    private void WriteWorkbook(IStatisticsResult result, CancellationToken ct)
    {
        try
        {
            using var workbook = new XLWorkbook();

            BuildSummarySheet(workbook, result);
            BuildGroupsSheet(workbook, ct);
            BuildWarningsSheet(workbook, ct);

            workbook.SaveAs(_outputStream);
        }
        catch (SurveyParsingException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new SurveyParsingException(
                $"Не удалось сохранить отчёт Excel: {exception.Message}",
                exception);
        }
    }

    private void BuildSummarySheet(IXLWorkbook workbook, IStatisticsResult result)
    {
        var sheet = workbook.Worksheets.Add("Summary");

        sheet.Cell(1, 1).Value = "Semester";
        sheet.Cell(1, 2).Value = _statisticsData.SemesterName;
        sheet.Cell(2, 1).Value = "Respondents";
        sheet.Cell(2, 2).Value = _statisticsData.RespondentCount;
        sheet.Cell(3, 1).Value = "Warnings";
        sheet.Cell(3, 2).Value = _statisticsData.Warnings.Count;
        sheet.Cell(4, 1).Value = "Result";
        sheet.Cell(4, 2).Value = result.GetType().Name;

        sheet.Range(1, 1, 4, 1).Style.Font.Bold = true;
        sheet.Columns().AdjustToContents();
    }

    private void BuildGroupsSheet(IXLWorkbook workbook, CancellationToken ct)
    {
        var sheet = workbook.Worksheets.Add("ByGroup");

        sheet.Cell(1, 1).Value = "Group";
        sheet.Cell(1, 2).Value = "Respondents";
        sheet.Cell(1, 3).Value = "Subjects";
        sheet.Range(1, 1, 1, 3).Style.Font.Bold = true;

        var groups = _statisticsData.Responses
            .GroupBy(response => response.Group, StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase);

        var row = 2;
        foreach (var group in groups)
        {
            ct.ThrowIfCancellationRequested();

            var subjectsCount = group.Sum(response => response.Subjects.Count);
            sheet.Cell(row, 1).Value = group.Key;
            sheet.Cell(row, 2).Value = group.Count();
            sheet.Cell(row, 3).Value = subjectsCount.ToString(CultureInfo.InvariantCulture);
            row++;
        }

        sheet.Columns().AdjustToContents();
    }

    private void BuildWarningsSheet(IXLWorkbook workbook, CancellationToken ct)
    {
        var sheet = workbook.Worksheets.Add("Warnings");

        sheet.Cell(1, 1).Value = "Index";
        sheet.Cell(1, 2).Value = "Warning";
        sheet.Range(1, 1, 1, 2).Style.Font.Bold = true;

        for (var index = 0; index < _statisticsData.Warnings.Count; index++)
        {
            ct.ThrowIfCancellationRequested();
            sheet.Cell(index + 2, 1).Value = index + 1;
            sheet.Cell(index + 2, 2).Value = _statisticsData.Warnings[index];
        }

        sheet.Columns().AdjustToContents();
    }
}