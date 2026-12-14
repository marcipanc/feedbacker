using System.Xml;
using ClosedXML.Excel;
using feedbacker.Application;
using feedbacker.Domain;

namespace feedbacker.Infrastructure;

public sealed class XlsxDataReader(Stream stream) : IDataReader
{
    private const string DataSheetName = "Данные";
    private const string GroupColumnTitle = "Твоя группа";
    private const string PersonalNameColumnTitle = "Имя Фамилия";
    private const string GeneralSubjectName = "General";
    private const int SubjectRowNumber = 1;
    private const int QuestionRowNumber = 2;
    private const int FirstDataRowNumber = 3;

    private readonly Stream _inputStream = stream ?? throw new ArgumentNullException(nameof(stream));

    public Task<IReadOnlyList<StudentResponse>> ReadAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var responses = ReadResponses(ct);
        return Task.FromResult<IReadOnlyList<StudentResponse>>(responses);
    }

    private List<StudentResponse> ReadResponses(CancellationToken ct)
    {
        try
        {
            using var ownedStream = _inputStream;
            using var workbook = new XLWorkbook(ownedStream);
            var worksheet = ResolveWorksheet(workbook);
            var columns = MapColumns(worksheet);
            var responses = new List<StudentResponse>();
            var lastRowNumber = worksheet.LastRowUsed()?.RowNumber() ?? 0;

            for (var rowNumber = FirstDataRowNumber; rowNumber <= lastRowNumber; rowNumber++)
            {
                ct.ThrowIfCancellationRequested();
                var response = ParseRow(worksheet.Row(rowNumber), columns);
                if (response is not null)
                    responses.Add(response);
            }

            return responses;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (InvalidReportFileException)
        {
            throw;
        }
        catch (Exception ex) when (ex is InvalidOperationException or InvalidDataException or FileFormatException
                                       or IOException or XmlException)
        {
            throw new InvalidReportFileException($"Не удалось прочитать Excel-файл опроса: {ex.Message}", ex);
        }

    }

    private static IXLWorksheet ResolveWorksheet(XLWorkbook workbook)
    {
        if (workbook.Worksheets.TryGetWorksheet(DataSheetName, out var dataWorksheet))
            return dataWorksheet;

        var firstWorksheet = workbook.Worksheets.FirstOrDefault();
        if (firstWorksheet is null)
            throw new InvalidReportFileException("Файл опроса не содержит ни одного листа.");

        return firstWorksheet;
    }

    private static List<ColumnDefinition> MapColumns(IXLWorksheet worksheet)
    {
        var lastColumnNumber = worksheet.LastColumnUsed()?.ColumnNumber() ?? 0;
        if (lastColumnNumber == 0)
            throw new InvalidReportFileException("Лист опроса пуст и не содержит заголовков.");

        var columns = new List<ColumnDefinition>();
        var currentSubject = string.Empty;

        for (var columnNumber = 1; columnNumber <= lastColumnNumber; columnNumber++)
        {
            var subjectHeader = NormalizeCellText(worksheet.Cell(SubjectRowNumber, columnNumber));
            if (!string.IsNullOrWhiteSpace(subjectHeader))
                currentSubject = subjectHeader;

            var questionTitle = NormalizeCellText(worksheet.Cell(QuestionRowNumber, columnNumber));
            if (string.IsNullOrWhiteSpace(questionTitle))
                continue;

            if (string.Equals(questionTitle, PersonalNameColumnTitle, StringComparison.OrdinalIgnoreCase))
                continue;

            var isGroupColumn = string.Equals(questionTitle, GroupColumnTitle, StringComparison.OrdinalIgnoreCase);
            var resolvedSubject = isGroupColumn
                ? string.Empty
                : (string.IsNullOrWhiteSpace(currentSubject) ? GeneralSubjectName : currentSubject);

            columns.Add(new ColumnDefinition(columnNumber, resolvedSubject, questionTitle, isGroupColumn));
        }

        if (!columns.Any(column => column.IsGroupColumn))
            throw new InvalidReportFileException($"В таблице отсутствует обязательный столбец \"{GroupColumnTitle}\".");

        return columns;
    }

    private static StudentResponse? ParseRow(IXLRow row, List<ColumnDefinition> columns)
    {
        var groupColumn = columns.First(column => column.IsGroupColumn);
        var groupValue = NormalizeCellText(row.Cell(groupColumn.ColumnNumber));
        if (string.IsNullOrWhiteSpace(groupValue))
            return null;

        var subjects = new Dictionary<string, SubjectData>(StringComparer.Ordinal);

        foreach (var column in columns)
        {
            if (column.IsGroupColumn)
                continue;

            var rawValue = NormalizeCellText(row.Cell(column.ColumnNumber));
            if (!subjects.TryGetValue(column.SubjectName, out var subjectData))
            {
                subjectData = new SubjectData
                {
                    SubjectName = column.SubjectName
                };
                subjects[column.SubjectName] = subjectData;
            }

            subjectData.Answers.Add(new QuestionAnswer
            {
                QuestionTitle = column.QuestionTitle,
                RawValue = string.IsNullOrWhiteSpace(rawValue) ? null : rawValue
            });
        }

        return new StudentResponse
        {
            Group = groupValue,
            Subjects = subjects
        };
    }

    private static string? NormalizeCellText(IXLCell cell)
    {
        if (cell.IsEmpty())
            return null;

        var text = cell.GetFormattedString().Trim();
        return string.IsNullOrEmpty(text) ? null : text;
    }

    private sealed record ColumnDefinition(
        int ColumnNumber,
        string SubjectName,
        string QuestionTitle,
        bool IsGroupColumn);
}