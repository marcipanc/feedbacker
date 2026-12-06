using System.Globalization;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using feedbacker.Application;
using feedbacker.Domain;

namespace feedbacker.Infrastructure;

public sealed class ClosedXmlSurveyReader : IDataReader
{
    private readonly Stream _workbookStream;
    private readonly ColumnMappingConfiguration _mappingConfiguration;

    public ClosedXmlSurveyReader(
        Stream workbookStream,
        ColumnMappingConfiguration mappingConfiguration)
    {
        ArgumentNullException.ThrowIfNull(workbookStream);
        ArgumentNullException.ThrowIfNull(mappingConfiguration);

        if (!workbookStream.CanRead)
        {
            throw new SurveyParsingException("Поток файла Excel недоступен для чтения.");
        }

        _workbookStream = workbookStream;
        _mappingConfiguration = mappingConfiguration;
    }

    public async Task<IStatisticsData> ReadAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (_workbookStream.CanSeek && _workbookStream.Length == 0)
        {
            throw new SurveyParsingException("Файл выгрузки пуст.");
        }

        return await Task.Run(() => ReadWorkbook(ct), ct);
    }

    private SurveyStatisticsData ReadWorkbook(CancellationToken ct)
    {
        try
        {
            using var workbook = new XLWorkbook(_workbookStream);
            var worksheet = workbook.Worksheets.FirstOrDefault()
                ?? throw new SurveyParsingException("В книге Excel отсутствует лист с данными опроса.");

            var usedRange = worksheet.RangeUsed()
                ?? throw new SurveyParsingException("Лист Excel не содержит заполненных ячеек.");

            var headerRowNumber = usedRange.FirstRow().RowNumber();
            var headersByColumn = ExtractHeaders(worksheet, headerRowNumber, usedRange.LastColumn().ColumnNumber());
            var matchedColumns = MatchColumns(headersByColumn);
            ValidateRequiredColumns(matchedColumns);

            var responses = new List<StudentResponse>();
            var warnings = new List<string>();
            var lastRowNumber = usedRange.LastRow().RowNumber();

            for (var rowNumber = headerRowNumber + 1; rowNumber <= lastRowNumber; rowNumber++)
            {
                ct.ThrowIfCancellationRequested();

                if (IsRowEmpty(worksheet, rowNumber, matchedColumns))
                {
                    continue;
                }

                var response = ParseRow(worksheet, rowNumber, matchedColumns, warnings);
                if (response is not null)
                {
                    responses.Add(response);
                }
            }

            if (responses.Count == 0)
            {
                throw new SurveyParsingException("В файле выгрузки не найдено ни одной корректной записи ответа.");
            }

            return new SurveyStatisticsData(_mappingConfiguration.SemesterName, responses, warnings);
        }
        catch (SurveyParsingException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new SurveyParsingException(
                $"Не удалось прочитать файл Excel: {exception.Message}",
                exception);
        }
    }

    private static Dictionary<int, string> ExtractHeaders(
        IXLWorksheet worksheet,
        int headerRowNumber,
        int lastColumnNumber)
    {
        var headers = new Dictionary<int, string>();
        for (var columnNumber = 1; columnNumber <= lastColumnNumber; columnNumber++)
        {
            var headerText = ReadCellAsString(worksheet.Cell(headerRowNumber, columnNumber));
            if (!string.IsNullOrWhiteSpace(headerText))
            {
                headers[columnNumber] = headerText;
            }
        }

        if (headers.Count == 0)
        {
            throw new SurveyParsingException("Строка заголовков таблицы пуста.");
        }

        return headers;
    }

    private Dictionary<int, ColumnMappingRule> MatchColumns(Dictionary<int, string> headersByColumn)
    {
        var matchedColumns = new Dictionary<int, ColumnMappingRule>();
        foreach (var (columnNumber, headerText) in headersByColumn)
        {
            var matchedRule = FindMatchingRule(headerText);
            if (matchedRule is not null)
            {
                matchedColumns[columnNumber] = matchedRule;
            }
        }

        return matchedColumns;
    }

    private ColumnMappingRule? FindMatchingRule(string headerText)
    {
        foreach (var rule in _mappingConfiguration.ColumnRules)
        {
            if (IsHeaderMatch(headerText, rule))
            {
                return rule;
            }
        }

        return null;
    }

    private static bool IsHeaderMatch(string headerText, ColumnMappingRule rule)
    {
        if (rule.IsRegex)
        {
            return Regex.IsMatch(
                headerText,
                rule.HeaderPattern,
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        return string.Equals(
            headerText.Trim(),
            rule.HeaderPattern.Trim(),
            StringComparison.OrdinalIgnoreCase);
    }

    private static void ValidateRequiredColumns(Dictionary<int, ColumnMappingRule> matchedColumns)
    {
        var matchedRoles = matchedColumns.Values
            .Select(rule => rule.Role)
            .ToHashSet();

        if (!matchedRoles.Contains(ColumnRole.GroupKey))
        {
            throw new SurveyParsingException(
                "Отсутствует обязательный столбец с академической группой студента.",
                nameof(ColumnRole.GroupKey));
        }
    }

    private static bool IsRowEmpty(
        IXLWorksheet worksheet,
        int rowNumber,
        Dictionary<int, ColumnMappingRule> matchedColumns)
    {
        foreach (var columnNumber in matchedColumns.Keys)
        {
            if (!string.IsNullOrWhiteSpace(ReadCellAsString(worksheet.Cell(rowNumber, columnNumber))))
            {
                return false;
            }
        }

        return true;
    }

    private StudentResponse? ParseRow(
        IXLWorksheet worksheet,
        int rowNumber,
        Dictionary<int, ColumnMappingRule> matchedColumns,
        List<string> warnings)
    {
        var rawGroup = ExtractGroupValue(worksheet, rowNumber, matchedColumns);
        if (!StudentGroup.TryParse(rawGroup, out var studentGroup))
        {
            warnings.Add($"Строка {rowNumber} пропущена: некорректное или пустое значение группы.");
            return null;
        }

        var subgroupMarker = ExtractSubgroupMarker(worksheet, rowNumber, matchedColumns);
        var selectedInstructor = ExtractSelectedInstructor(worksheet, rowNumber, matchedColumns);
        var subjectsByName = new Dictionary<string, SubjectData>(StringComparer.OrdinalIgnoreCase);

        foreach (var (columnNumber, rule) in matchedColumns)
        {
            if (rule.Role == ColumnRole.IgnorePersonalData
                || rule.Role == ColumnRole.GroupKey
                || rule.Role == ColumnRole.SubgroupMarker
                || rule.Role == ColumnRole.PracticeInstructorSelector)
            {
                continue;
            }

            var rawValue = ReadCellAsString(worksheet.Cell(rowNumber, columnNumber));
            if (ShouldSkipCellValue(rawValue, rule.Role))
            {
                continue;
            }

            var normalizedValue = NormalizeCellValue(rawValue, rule, subgroupMarker, selectedInstructor);
            if (normalizedValue is null)
            {
                continue;
            }

            var subjectName = string.IsNullOrWhiteSpace(rule.SubjectName)
                ? "Общее"
                : rule.SubjectName;

            var subjectData = GetOrCreateSubject(subjectsByName, subjectName);
            subjectData.Answers.Add(new QuestionAnswer
            {
                QuestionTitle = BuildQuestionTitle(rule),
                RawValue = normalizedValue
            });
        }

        return new StudentResponse
        {
            Group = studentGroup.Value,
            Subjects = subjectsByName
        };
    }

    private static string? ExtractGroupValue(
        IXLWorksheet worksheet,
        int rowNumber,
        Dictionary<int, ColumnMappingRule> matchedColumns)
    {
        foreach (var (columnNumber, rule) in matchedColumns)
        {
            if (rule.Role == ColumnRole.GroupKey)
            {
                var value = ReadCellAsString(worksheet.Cell(rowNumber, columnNumber));
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }
        }

        return null;
    }

    private static string? ExtractSubgroupMarker(
        IXLWorksheet worksheet,
        int rowNumber,
        Dictionary<int, ColumnMappingRule> matchedColumns)
    {
        foreach (var (columnNumber, rule) in matchedColumns)
        {
            if (rule.Role == ColumnRole.SubgroupMarker)
            {
                var value = ReadCellAsString(worksheet.Cell(rowNumber, columnNumber));
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value.Trim();
                }
            }
        }

        return null;
    }

    private static string? ExtractSelectedInstructor(
        IXLWorksheet worksheet,
        int rowNumber,
        Dictionary<int, ColumnMappingRule> matchedColumns)
    {
        foreach (var (columnNumber, rule) in matchedColumns)
        {
            if (rule.Role == ColumnRole.PracticeInstructorSelector)
            {
                var value = ReadCellAsString(worksheet.Cell(rowNumber, columnNumber));
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value.Trim();
                }
            }
        }

        return null;
    }

    private bool ShouldSkipCellValue(string? rawValue, ColumnRole role)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return true;
        }

        if (role != ColumnRole.Comment)
        {
            return false;
        }

        var normalizedToken = rawValue.Trim().ToLowerInvariant();
        return _mappingConfiguration.IgnoredCommentTokens.Contains(normalizedToken);
    }

    private static string? NormalizeCellValue(
        string? rawValue,
        ColumnMappingRule rule,
        string? subgroupMarker,
        string? selectedInstructor)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return null;
        }

        var trimmedValue = rawValue.Trim();
        var instructorSuffix = !string.IsNullOrWhiteSpace(rule.InstructorName)
            ? $" [instructor:{rule.InstructorName}]"
            : !string.IsNullOrWhiteSpace(selectedInstructor)
                ? $" [instructor:{selectedInstructor}]"
                : string.Empty;

        var subgroupSuffix = !string.IsNullOrWhiteSpace(subgroupMarker)
            ? $" [subgroup:{subgroupMarker}]"
            : string.Empty;

        return trimmedValue + instructorSuffix + subgroupSuffix;
    }

    private static SubjectData GetOrCreateSubject(
        Dictionary<string, SubjectData> subjectsByName,
        string subjectName)
    {
        if (!subjectsByName.TryGetValue(subjectName, out var subjectData))
        {
            subjectData = new SubjectData
            {
                SubjectName = subjectName
            };
            subjectsByName[subjectName] = subjectData;
        }

        return subjectData;
    }

    private static string BuildQuestionTitle(ColumnMappingRule rule)
    {
        if (!string.IsNullOrWhiteSpace(rule.MetricCode))
        {
            return rule.MetricCode;
        }

        return rule.HeaderPattern;
    }

    private static string? ReadCellAsString(IXLCell cell)
    {
        if (cell.IsEmpty())
        {
            return null;
        }

        return cell.GetFormattedString().Trim();
    }
}