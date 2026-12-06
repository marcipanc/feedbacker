using System.Text;
using ClosedXML.Excel;
using FakeItEasy;
using feedbacker.Application;
using feedbacker.Domain;
using feedbacker.Infrastructure;

namespace Tests;

public class InfrastructureTests
{
    [Test]
    public async Task ClosedXmlSurveyReader_SkipsEmptyCells_AndIgnoresCommentTokens()
    {
        using var stream = new MemoryStream();
        CreateSurveyWorkbook(
            stream,
            headers: ["Группа", "Подгруппа", "Матан: Оценка", "Матан: Комментарий", "ФИО"],
            rows:
            [
                ["ФТ-101-1", "А", "4", "  ", "Иван Иванов"],
                ["ФТ-101-1", "Б", "", "нет", "Пётр Петров"],
                ["ФТ-101-1", "Б", "5", "Отличный курс", "Анна Смирнова"],
                ["", "", "", "", ""]
            ]);

        var config = new ColumnMappingConfiguration(
            semesterName: "2026-Autumn",
            multiSelectSeparator: ',',
            ignoredCommentTokens: ["-", "нет", "н/д"],
            columnRules:
            [
                new("Группа", false, ColumnRole.GroupKey, true, null, null, null, null),
                new("Подгруппа", false, ColumnRole.SubgroupMarker, false, null, null, null, null),
                new("Матан: Оценка", false, ColumnRole.ScaleScore, false, "Матан", "Оценка", null, null),
                new("Матан: Комментарий", false, ColumnRole.Comment, false, "Матан", "Комментарий", null, null),
                new("ФИО", false, ColumnRole.IgnorePersonalData, false, null, null, null, null)
            ]);

        var reader = new ClosedXmlSurveyReader(stream, config);
        var data = (SurveyStatisticsData)await reader.ReadAsync();

        Assert.That(data.Warnings, Is.Empty);
        Assert.That(data.RespondentCount, Is.EqualTo(3));

        var firstAnswers = data.Responses[0].Subjects["Матан"].Answers;
        Assert.That(firstAnswers, Has.Count.EqualTo(1));
        Assert.That(firstAnswers[0].RawValue, Is.EqualTo("4 [subgroup:А]"));

        Assert.That(data.Responses[1].Subjects, Is.Empty);

        var thirdAnswers = data.Responses[2].Subjects["Матан"].Answers;
        Assert.That(thirdAnswers, Has.Count.EqualTo(2));
        Assert.That(thirdAnswers.Any(a => a.RawValue == "5 [subgroup:Б]"), Is.True);
        Assert.That(thirdAnswers.Any(a => a.RawValue == "Отличный курс [subgroup:Б]"), Is.True);
    }

    [Test]
    public void ClosedXmlSurveyReader_WhenStreamNotReadableOrEmpty_ThrowsSurveyParsingException()
    {
        var config = new ColumnMappingConfiguration(
            semesterName: "2026-Autumn",
            multiSelectSeparator: ',',
            ignoredCommentTokens: Array.Empty<string>(),
            columnRules:
            [
                new("Группа", false, ColumnRole.GroupKey, true, null, null, null, null)
            ]);

        var unreadableStream = A.Fake<Stream>();
        A.CallTo(() => unreadableStream.CanRead).Returns(false);

        Assert.Throws<SurveyParsingException>(() =>
            _ = new ClosedXmlSurveyReader(unreadableStream, config));

        using var emptyStream = new MemoryStream();
        var reader = new ClosedXmlSurveyReader(emptyStream, config);

        Assert.ThrowsAsync<SurveyParsingException>(async () =>
            await reader.ReadAsync());
    }

    [Test]
    public void ClosedXmlSurveyReader_WhenWorkbookCorrupted_ThrowsSurveyParsingException()
    {
        var config = new ColumnMappingConfiguration(
            semesterName: "2026-Autumn",
            multiSelectSeparator: ',',
            ignoredCommentTokens: Array.Empty<string>(),
            columnRules:
            [
                new("Группа", false, ColumnRole.GroupKey, true, null, null, null, null)
            ]);

        using var corruptedStream = new MemoryStream(Encoding.UTF8.GetBytes("not an xlsx archive"));
        var reader = new ClosedXmlSurveyReader(corruptedStream, config);

        Assert.ThrowsAsync<SurveyParsingException>(async () =>
            await reader.ReadAsync());
    }

    [Test]
    public async Task ClosedXmlReportExporter_CreatesExpectedSheets_AndPopulatesSummaryAndWarnings()
    {
        var responses = new List<StudentResponse>
        {
            new()
            {
                Group = "ФТ-101-1",
                Subjects = new Dictionary<string, SubjectData>
                {
                    ["Матан"] = new() { SubjectName = "Матан" }
                }
            },
            new()
            {
                Group = "ФТ-101-2",
                Subjects = new Dictionary<string, SubjectData>()
            }
        };

        var statsData = new SurveyStatisticsData(
            "2026-Autumn",
            responses,
            ["Строка 5 пропущена: некорректная группа"]);

        var result = A.Fake<IStatisticsResult>();

        using var outputStream = new MemoryStream();
        var exporter = new ClosedXmlReportExporter(outputStream, statsData);
        await exporter.ExportAsync(result);

        outputStream.Position = 0;
        using var workbook = new XLWorkbook(outputStream);

        Assert.That(workbook.Worksheets.Select(ws => ws.Name).ToArray(),
            Is.EqualTo(new[] { "Summary", "ByGroup", "Warnings" }));

        var summary = workbook.Worksheet("Summary");
        Assert.That(summary.Cell(1, 2).GetString(), Is.EqualTo("2026-Autumn"));
        Assert.That(summary.Cell(2, 2).GetValue<int>(), Is.EqualTo(2));
        Assert.That(summary.Cell(3, 2).GetValue<int>(), Is.EqualTo(1));

        var warnings = workbook.Worksheet("Warnings");
        Assert.That(warnings.Cell(2, 2).GetString(),
            Is.EqualTo("Строка 5 пропущена: некорректная группа"));
    }

    [Test]
    public void ClosedXmlReportExporter_WhenStreamNotWritable_ThrowsSurveyParsingException()
    {
        var statsData = new SurveyStatisticsData("2026-Autumn", Array.Empty<StudentResponse>());
        var unwritableStream = A.Fake<Stream>();
        A.CallTo(() => unwritableStream.CanWrite).Returns(false);

        Assert.Throws<SurveyParsingException>(() =>
            _ = new ClosedXmlReportExporter(unwritableStream, statsData));
    }

    private static void CreateSurveyWorkbook(
        Stream targetStream,
        IReadOnlyList<string> headers,
        IReadOnlyList<IReadOnlyList<string>> rows)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Responses");

        for (var col = 0; col < headers.Count; col++)
        {
            sheet.Cell(1, col + 1).Value = headers[col];
        }

        for (var rowIdx = 0; rowIdx < rows.Count; rowIdx++)
        {
            for (var colIdx = 0; colIdx < rows[rowIdx].Count; colIdx++)
            {
                sheet.Cell(rowIdx + 2, colIdx + 1).Value = rows[rowIdx][colIdx];
            }
        }

        workbook.SaveAs(targetStream);
        targetStream.Position = 0;
    }
}