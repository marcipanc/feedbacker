using ClosedXML.Excel;
using feedbacker.Application;

namespace feedbacker.Infrastructure;

internal static class NpsSheetBuilder
{
    public static void Build(IXLWorksheet sheet, NpsSection nps)
    {
        sheet.Cell(1, 1).Value = "Вопрос";
        sheet.Cell(1, 2).Value = nps.Question;
        sheet.Cell(2, 1).Value = "Всего ответов";
        sheet.Cell(2, 2).Value = nps.TotalResponses;
        sheet.Cell(3, 1).Value = "NPS";
        sheet.Cell(3, 2).Value = XlsxFormatting.FormatNullableNumber(nps.Value);

        sheet.Cell(5, 1).Value = "Оценка / Индекс";
        sheet.Cell(5, 2).Value = "Количество";
        sheet.Row(5).Style.Font.Bold = true;

        var rowIndex = 6;
        for (var i = 0; i < nps.Distribution.Count; i++)
        {
            sheet.Cell(rowIndex, 1).Value = i;
            sheet.Cell(rowIndex, 2).Value = nps.Distribution[i];
            rowIndex++;
        }

        sheet.Columns().AdjustToContents();
    }
}