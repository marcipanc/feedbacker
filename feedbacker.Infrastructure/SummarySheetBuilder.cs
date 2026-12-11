using ClosedXML.Excel;
using feedbacker.Application;

namespace feedbacker.Infrastructure;

internal static class SummarySheetBuilder
{
    public static void Build(IXLWorksheet sheet, SurveyReport report)
    {
        var rowIndex = 1;
        sheet.Cell(rowIndex, 1).Value = report.Info.Semester;
        sheet.Cell(rowIndex, 1).Style.Font.Bold = true;
        rowIndex += 2;

        var scoreKeys = report.Summary.Subjects
            .SelectMany(item => item.Scores.Keys)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var subjectColumn = 1;
        var currentColumn = 2;
        var scoreColumnMap = new Dictionary<string, int>(StringComparer.Ordinal);

        sheet.Cell(rowIndex, subjectColumn).Value = "Предмет";
        foreach (var scoreKey in scoreKeys)
        {
            scoreColumnMap[scoreKey] = currentColumn;
            sheet.Cell(rowIndex, currentColumn).Value = scoreKey;
            currentColumn++;
        }

        var votesColumn = currentColumn++;
        var percentColumn = currentColumn;
        sheet.Cell(rowIndex, votesColumn).Value = "Лучший курс";
        sheet.Cell(rowIndex, percentColumn).Value = "Лучший курс %";
        sheet.Row(rowIndex).Style.Font.Bold = true;
        rowIndex++;

        foreach (var item in report.Summary.Subjects)
        {
            sheet.Cell(rowIndex, subjectColumn).Value = item.Subject;
            foreach (var scoreKey in scoreKeys)
            {
                var column = scoreColumnMap[scoreKey];
                var hasValue = item.Scores.TryGetValue(scoreKey, out var scoreValue);
                sheet.Cell(rowIndex, column).Value = XlsxFormatting.FormatNullableNumber(hasValue ? scoreValue : null);
            }

            sheet.Cell(rowIndex, votesColumn).Value = item.BestCourseVotes;
            sheet.Cell(rowIndex, percentColumn).Value = XlsxFormatting.FormatPercent(item.BestCoursePercent);
            rowIndex++;
        }

        var practitionerStartColumn = percentColumn + 2;
        var practitionerRow = 3;
        sheet.Cell(practitionerRow, practitionerStartColumn).Value = "Разбивка оценки преподавателя практик по подгруппам";
        sheet.Cell(practitionerRow, practitionerStartColumn).Style.Font.Bold = true;
        practitionerRow++;

        var subjectHeaders = report.Summary.PractitionerByGroup
            .SelectMany(row => row.ScoreBySubject.Keys)
            .Concat(report.Summary.StreamTotal.ScoreBySubject.Keys)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var groupCol = practitionerStartColumn;
        var countCol = practitionerStartColumn + 1;
        var subjectColMap = new Dictionary<string, int>(StringComparer.Ordinal);
        var nextSubjectCol = practitionerStartColumn + 2;

        sheet.Cell(practitionerRow, groupCol).Value = "Группа";
        sheet.Cell(practitionerRow, countCol).Value = "Кол-во ответов";
        foreach (var subjectName in subjectHeaders)
        {
            subjectColMap[subjectName] = nextSubjectCol;
            sheet.Cell(practitionerRow, nextSubjectCol).Value = subjectName;
            nextSubjectCol++;
        }

        sheet.Row(practitionerRow).Style.Font.Bold = true;
        practitionerRow++;

        foreach (var groupRow in report.Summary.PractitionerByGroup)
        {
            practitionerRow = WriteGroupScoresRow(sheet, practitionerRow, groupCol, countCol, subjectColMap, groupRow);
        }

        WriteGroupScoresRow(sheet, practitionerRow, groupCol, countCol, subjectColMap, report.Summary.StreamTotal);
        sheet.Columns().AdjustToContents();
    }

    private static int WriteGroupScoresRow(
        IXLWorksheet sheet,
        int rowIndex,
        int groupCol,
        int countCol,
        IReadOnlyDictionary<string, int> subjectColMap,
        GroupScoresRow rowData)
    {
        sheet.Cell(rowIndex, groupCol).Value = string.IsNullOrWhiteSpace(rowData.Group)
            ? XlsxFormatting.TotalStreamLabel
            : rowData.Group;
        sheet.Cell(rowIndex, countCol).Value = rowData.ResponsesCount;

        foreach (var pair in subjectColMap)
        {
            var hasValue = rowData.ScoreBySubject.TryGetValue(pair.Key, out var score);
            sheet.Cell(rowIndex, pair.Value).Value = XlsxFormatting.FormatNullableNumber(hasValue ? score : null);
        }

        return rowIndex + 1;
    }
}