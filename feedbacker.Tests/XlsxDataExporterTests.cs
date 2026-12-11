using ClosedXML.Excel;
using feedbacker.Application;
using feedbacker.Infrastructure;

namespace Tests;

public class XlsxDataExporterTests
{
    [Test]
    public async Task ExportAsync_CreatesExpectedSheetsAndFormatsNullsAsDash()
    {
        var report = new SurveyReport(
            Info: new ReportInfo("1 семестр 2025-2026 учебного года", 72, 0, 4),
            Summary: new SummarySection(
                Subjects:
                [
                    new SubjectSummaryRow(
                        Subject: "Матан",
                        BestCourseVotes: 54,
                        BestCoursePercent: 75.0,
                        Scores: new Dictionary<string, double?>
                        {
                            ["Лектор"] = 3.64,
                            ["Практик"] = null
                        })
                ],
                PractitionerByGroup:
                [
                    new GroupScoresRow(
                        Group: "ФТ 101-1",
                        ResponsesCount: 5,
                        ScoreBySubject: new Dictionary<string, double?>
                        {
                            ["Матан"] = 3.8
                        })
                ],
                StreamTotal: new GroupScoresRow(
                    Group: "Весь поток",
                    ResponsesCount: 72,
                    ScoreBySubject: new Dictionary<string, double?>
                    {
                        ["Матан"] = 3.5
                    }),
                BestCourses:
                [
                    new BestCourseRow("Матан", 54, 75.0)
                ]),
            Subjects:
            [
                new SubjectSection(
                    Subject: "Матан",
                    TotalResponses: 72,
                    MainTable: new SubjectTable(
                        ColumnHeaders: ["Лектор", "Практик"],
                        Rows:
                        [
                            new SubjectGroupRow(
                                Group: "ФТ 101-1",
                                ResponsesCount: 5,
                                NumericMetrics: new Dictionary<string, double?>
                                {
                                    ["Лектор"] = 3.8,
                                    ["Практик"] = null
                                },
                                TextMetrics: new Dictionary<string, string?>())
                        ],
                        TotalRow: new SubjectGroupRow(
                            Group: "Всего",
                            ResponsesCount: 72,
                            NumericMetrics: new Dictionary<string, double?>
                            {
                                ["Лектор"] = 3.6,
                                ["Практик"] = 3.4
                            },
                            TextMetrics: new Dictionary<string, string?>())),
                    AdditionalTables: [],
                    Charts:
                    [
                        new ChartData(
                            Title: "Сложность контрольных",
                            Items:
                            [
                                new DistributionItem("Сбалансированные", 58, 81.7)
                            ])
                    ],
                    Comments:
                    [
                        new SubjectComment(
                            Group: "ФТ 101-1",
                            Text: null,
                            ExtraInfo: new Dictionary<string, string?>
                            {
                                ["Практик"] = "Иванов И.И."
                            })
                    ])
            ],
            GeneralComments: new GeneralCommentsSection(
                Items:
                [
                    new GeneralComment("ФТ 101-1", "Всё супер"),
                    new GeneralComment("ФТ 101-2", "")
                ]),
            Nps: new NpsSection(
                Question: "Готовы порекомендовать?",
                TotalResponses: 72,
                Distribution: [0, 0, 3, 2, 1, 5, 2, 7, 8, 26, 8],
                Value: 18.06));

        using var stream = new MemoryStream();
        var exporter = new XlsxDataExporter(stream);

        await exporter.ExportAsync(report, CancellationToken.None);

        stream.Position = 0;
        using var workbook = new XLWorkbook(stream);

        Assert.That(workbook.Worksheets.Any(ws => ws.Name == "Сводка"), Is.True);
        Assert.That(workbook.Worksheets.Any(ws => ws.Name == "Матан"), Is.True);
        Assert.That(workbook.Worksheets.Any(ws => ws.Name == "Общие комментарии"), Is.True);
        Assert.That(workbook.Worksheets.Any(ws => ws.Name == "NPS"), Is.True);

        var summarySheet = workbook.Worksheet("Сводка");
        Assert.That(summarySheet.Cell(4, 1).GetString(), Is.EqualTo("Матан"));
        Assert.That(summarySheet.Cell(4, 3).GetString(), Is.EqualTo("-"));

        var generalCommentsSheet = workbook.Worksheet("Общие комментарии");
        Assert.That(generalCommentsSheet.Cell(3, 2).GetString(), Is.EqualTo("-"));

        var npsSheet = workbook.Worksheet("NPS");
        Assert.That(npsSheet.Cell(3, 2).GetString(), Is.EqualTo("18.06"));
    }

    [Test]
    public async Task ExportAsync_SanitizesInvalidAndLongSheetNames()
    {
        var longInvalidName = "Курс: Тест / \\ ? * [ ] Очень длинное название листа для проверки обрезки до 31 символа";
        var report = CreateMinimalReport(longInvalidName);

        using var stream = new MemoryStream();
        var exporter = new XlsxDataExporter(stream);

        await exporter.ExportAsync(report, CancellationToken.None);

        stream.Position = 0;
        using var workbook = new XLWorkbook(stream);

        var customSheet = workbook.Worksheets.First(ws =>
            ws.Name is not ("Сводка" or "Общие комментарии" or "NPS"));

        Assert.That(customSheet.Name.Length, Is.LessThanOrEqualTo(31));
        Assert.That(customSheet.Name, Does.Not.Contain(":"));
        Assert.That(customSheet.Name, Does.Not.Contain("/"));
        Assert.That(customSheet.Name, Does.Not.Contain("\\"));
        Assert.That(customSheet.Name, Does.Not.Contain("?"));
        Assert.That(customSheet.Name, Does.Not.Contain("*"));
        Assert.That(customSheet.Name, Does.Not.Contain("["));
        Assert.That(customSheet.Name, Does.Not.Contain("]"));
    }

    [Test]
    public void ExportAsync_WhenReportIsNull_ThrowsArgumentNullException()
    {
        using var stream = new MemoryStream();
        var exporter = new XlsxDataExporter(stream);

        Assert.ThrowsAsync<ArgumentNullException>(async () =>
            await exporter.ExportAsync(null!, CancellationToken.None));
    }

    private static SurveyReport CreateMinimalReport(string subjectName) =>
        new(
            Info: new ReportInfo("1 семестр", 10, 0, 4),
            Summary: new SummarySection(
                Subjects: [],
                PractitionerByGroup: [],
                StreamTotal: new GroupScoresRow("Весь поток", 10, new Dictionary<string, double?>()),
                BestCourses: []),
            Subjects:
            [
                new SubjectSection(
                    Subject: subjectName,
                    TotalResponses: 10,
                    MainTable: new SubjectTable(
                        ColumnHeaders: [],
                        Rows: [],
                        TotalRow: new SubjectGroupRow(
                            Group: "Всего",
                            ResponsesCount: 10,
                            NumericMetrics: new Dictionary<string, double?>(),
                            TextMetrics: new Dictionary<string, string?>())),
                    AdditionalTables: [],
                    Charts: [],
                    Comments: [])
            ],
            GeneralComments: new GeneralCommentsSection([]),
            Nps: new NpsSection("NPS", 10, [], null));
}