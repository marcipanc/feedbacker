using ClosedXML.Excel;
using feedbacker.Application;

namespace feedbacker.Infrastructure;

internal static class GeneralCommentsSheetBuilder
{
    public static void Build(IXLWorksheet sheet, GeneralCommentsSection section)
    {
        sheet.Cell(1, 1).Value = "Группа";
        sheet.Cell(1, 2).Value = "Свободный комментарий";
        sheet.Row(1).Style.Font.Bold = true;

        var rowIndex = 2;
        foreach (var item in section.Items)
        {
            sheet.Cell(rowIndex, 1).Value = item.Group;
            sheet.Cell(rowIndex, 2).Value = string.IsNullOrWhiteSpace(item.Text)
                ? XlsxFormatting.EmptyValuePlaceholder
                : item.Text;
            rowIndex++;
        }

        sheet.Columns().AdjustToContents();
    }
}