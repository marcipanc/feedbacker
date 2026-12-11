using ClosedXML.Excel;
using feedbacker.Application;

namespace feedbacker.Infrastructure;

internal static class SubjectSheetBuilder
{
    public static void Build(IXLWorksheet sheet, SubjectSection subject)
    {
        var currentRow = 1;
        sheet.Cell(currentRow, 1).Value = subject.Subject;
        sheet.Cell(currentRow, 1).Style.Font.Bold = true;
        currentRow += 2;

        currentRow = WriteTable(sheet, currentRow, subject.MainTable);
        currentRow++;

        foreach (var additionalTable in subject.AdditionalTables)
        {
            currentRow = WriteTable(sheet, currentRow, additionalTable);
            currentRow++;
        }

        currentRow = WriteCharts(sheet, currentRow, subject.Charts);
        WriteComments(sheet, currentRow, subject.Comments);

        sheet.Columns().AdjustToContents();
    }

    private static int WriteTable(IXLWorksheet sheet, int startRow, SubjectTable table)
    {
        var rowIndex = startRow;
        var metricHeaders = table.ColumnHeaders.ToList();

        sheet.Cell(rowIndex, 1).Value = "Группа";
        sheet.Cell(rowIndex, 2).Value = "Кол-во ответов";

        for (var i = 0; i < metricHeaders.Count; i++)
        {
            sheet.Cell(rowIndex, 3 + i).Value = metricHeaders[i];
        }

        sheet.Row(rowIndex).Style.Font.Bold = true;
        rowIndex++;

        foreach (var row in table.Rows)
        {
            rowIndex = WriteGroupRow(sheet, rowIndex, metricHeaders, row);
        }

        var totalRowToWrite = string.IsNullOrWhiteSpace(table.TotalRow.Group)
            ? table.TotalRow with { Group = XlsxFormatting.TotalRowLabel }
            : table.TotalRow;

        return WriteGroupRow(sheet, rowIndex, metricHeaders, totalRowToWrite);
    }

    private static int WriteGroupRow(
        IXLWorksheet sheet,
        int rowIndex,
        IReadOnlyList<string> metricHeaders,
        SubjectGroupRow row)
    {
        sheet.Cell(rowIndex, 1).Value = row.Group;
        sheet.Cell(rowIndex, 2).Value = row.ResponsesCount;

        for (var i = 0; i < metricHeaders.Count; i++)
        {
            var header = metricHeaders[i];
            var col = 3 + i;

            if (row.NumericMetrics.TryGetValue(header, out var numericValue))
            {
                sheet.Cell(rowIndex, col).Value = XlsxFormatting.FormatNullableNumber(numericValue);
                continue;
            }

            if (row.TextMetrics.TryGetValue(header, out var textValue))
            {
                sheet.Cell(rowIndex, col).Value = string.IsNullOrWhiteSpace(textValue)
                    ? XlsxFormatting.EmptyValuePlaceholder
                    : textValue;
                continue;
            }

            sheet.Cell(rowIndex, col).Value = XlsxFormatting.EmptyValuePlaceholder;
        }

        return rowIndex + 1;
    }

    private static int WriteCharts(IXLWorksheet sheet, int startRow, IReadOnlyList<ChartData> charts)
    {
        var currentRow = startRow;

        foreach (var chart in charts)
        {
            sheet.Cell(currentRow, 1).Value = chart.Title;
            sheet.Cell(currentRow, 1).Style.Font.Bold = true;
            currentRow++;

            sheet.Cell(currentRow, 1).Value = "Вариант";
            sheet.Cell(currentRow, 2).Value = "Кол-во";
            sheet.Cell(currentRow, 3).Value = "Доля %";
            currentRow++;

            foreach (var item in chart.Items)
            {
                sheet.Cell(currentRow, 1).Value = item.Option;
                sheet.Cell(currentRow, 2).Value = item.Count;
                sheet.Cell(currentRow, 3).Value = XlsxFormatting.FormatPercent(item.Percent);
                currentRow++;
            }

            currentRow++;
        }

        return currentRow;
    }

    private static void WriteComments(IXLWorksheet sheet, int startRow, IReadOnlyList<SubjectComment> comments)
    {
        if (comments.Count == 0)
            return;

        var currentRow = startRow;
        var extraKeys = comments
            .SelectMany(comment => comment.ExtraInfo.Keys)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        sheet.Cell(currentRow, 1).Value = "Комментарии";
        sheet.Cell(currentRow, 1).Style.Font.Bold = true;
        currentRow++;

        var col = 1;
        sheet.Cell(currentRow, col++).Value = "Группа";
        foreach (var extraKey in extraKeys)
        {
            sheet.Cell(currentRow, col++).Value = extraKey;
        }

        sheet.Cell(currentRow, col).Value = "Свободный комментарий";
        sheet.Row(currentRow).Style.Font.Bold = true;
        currentRow++;

        foreach (var comment in comments)
        {
            var commentCol = 1;
            sheet.Cell(currentRow, commentCol++).Value = comment.Group;
            foreach (var extraKey in extraKeys)
            {
                var hasExtra = comment.ExtraInfo.TryGetValue(extraKey, out var extraVal);
                sheet.Cell(currentRow, commentCol++).Value = string.IsNullOrWhiteSpace(hasExtra ? extraVal : null)
                    ? XlsxFormatting.EmptyValuePlaceholder
                    : extraVal!;
            }

            sheet.Cell(currentRow, commentCol).Value = string.IsNullOrWhiteSpace(comment.Text)
                ? XlsxFormatting.EmptyValuePlaceholder
                : comment.Text;
            currentRow++;
        }
    }
}