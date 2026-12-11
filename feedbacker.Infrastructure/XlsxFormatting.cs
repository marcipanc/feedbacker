using System.Globalization;

namespace feedbacker.Infrastructure;

internal static class XlsxFormatting
{
    public const string EmptyValuePlaceholder = "-";
    public const string SummarySheetName = "Сводка";
    public const string GeneralCommentsSheetName = "Общие комментарии";
    public const string NpsSheetName = "NPS";
    public const string TotalStreamLabel = "Весь поток";
    public const string TotalRowLabel = "Всего";

    public static string FormatNullableNumber(double? value)
    {
        return !value.HasValue ?
            EmptyValuePlaceholder :
            value.Value.ToString("0.##", CultureInfo.InvariantCulture);
    }

    public static string FormatPercent(double percent) =>
        $"{percent.ToString("0.#", CultureInfo.InvariantCulture)}%";

    public static string SanitizeSheetName(string rawName)
    {
        var invalidChars = new[] { '\\', '/', '?', '*', ':', '[', ']' };
        var cleaned = new string(rawName.Where(ch => !invalidChars.Contains(ch)).ToArray()).Trim();
        if (string.IsNullOrEmpty(cleaned))
            cleaned = "Курс";

        return cleaned.Length > 31 ? cleaned[..31] : cleaned;
    }
}