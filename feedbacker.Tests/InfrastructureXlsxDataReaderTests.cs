using System.Text;
using ClosedXML.Excel;
using feedbacker.Application;
using feedbacker.Infrastructure;

namespace Tests;

public class XlsxDataReaderTests
{
    [Test]
    public async Task ReadAsync_ParsesSubjectsGeneralQuestionsAndIgnoresPersonalData()
    {
        using var stream = CreateWorkbookStream(sheet =>
        {
            sheet.Cell(1, 1).Value = string.Empty;
            sheet.Cell(2, 1).Value = "Твоя группа";

            sheet.Cell(1, 2).Value = string.Empty;
            sheet.Cell(2, 2).Value = "Какова вероятность рекомендации";

            sheet.Cell(1, 3).Value = "Дискретка";
            sheet.Cell(2, 3).Value = "Полезность задач";

            sheet.Cell(1, 4).Value = string.Empty;
            sheet.Cell(2, 4).Value = "Свободный комментарий";

            sheet.Cell(1, 5).Value = string.Empty;
            sheet.Cell(2, 5).Value = "Имя Фамилия";

            sheet.Cell(3, 1).Value = "ФТ 201-1";
            sheet.Cell(3, 2).Value = 9;
            sheet.Cell(3, 3).Value = 4;
            sheet.Cell(3, 4).Value = string.Empty;
            sheet.Cell(3, 5).Value = "Иван Иванов";
        });

        var reader = new XlsxDataReader(stream);
        var responses = await reader.ReadAsync(CancellationToken.None);

        Assert.That(responses, Has.Count.EqualTo(1));
        var studentResponse = responses[0];
        Assert.That(studentResponse.Group, Is.EqualTo("ФТ 201-1"));
        Assert.That(studentResponse.Subjects.ContainsKey("General"), Is.True);
        Assert.That(studentResponse.Subjects.ContainsKey("Дискретка"), Is.True);
        Assert.That(studentResponse.Subjects["General"].Answers[0].QuestionTitle, Is.EqualTo("Какова вероятность рекомендации"));
        Assert.That(studentResponse.Subjects["General"].Answers[0].RawValue, Is.EqualTo("9"));
        Assert.That(studentResponse.Subjects["Дискретка"].Answers[0].QuestionTitle, Is.EqualTo("Полезность задач"));
        Assert.That(studentResponse.Subjects["Дискретка"].Answers[0].RawValue, Is.EqualTo("4"));
        Assert.That(studentResponse.Subjects["Дискретка"].Answers[1].QuestionTitle, Is.EqualTo("Свободный комментарий"));
        Assert.That(studentResponse.Subjects["Дискретка"].Answers[1].RawValue, Is.Null);

        var hasPersonalQuestion = studentResponse.Subjects.Values
            .SelectMany(subject => subject.Answers)
            .Any(answer => answer.QuestionTitle == "Имя Фамилия" || answer.RawValue == "Иван Иванов");
        Assert.That(hasPersonalQuestion, Is.False);
    }

    [Test]
    public async Task ReadAsync_SkipsRowsWithoutGroup_AndKeepsNullInsteadOfZero()
    {
        using var stream = CreateWorkbookStream(sheet =>
        {
            sheet.Cell(2, 1).Value = "Твоя группа";
            sheet.Cell(1, 2).Value = "Матан";
            sheet.Cell(2, 2).Value = "Оценка лектора";

            sheet.Cell(3, 1).Value = string.Empty;
            sheet.Cell(3, 2).Value = 5;

            sheet.Cell(4, 1).Value = "ФТ-201-2";
            sheet.Cell(4, 2).Value = string.Empty;
        });

        var reader = new XlsxDataReader(stream);
        var responses = await reader.ReadAsync(CancellationToken.None);

        Assert.That(responses, Has.Count.EqualTo(1));
        Assert.That(responses[0].Group, Is.EqualTo("ФТ-201-2"));
        Assert.That(responses[0].Subjects["Матан"].Answers[0].RawValue, Is.Null);
    }

    [Test]
    public void ReadAsync_WhenGroupColumnIsMissing_ThrowsInvalidDataException()
    {
        using var stream = CreateWorkbookStream(sheet =>
        {
            sheet.Cell(1, 1).Value = "Дискретка";
            sheet.Cell(2, 1).Value = "Полезность задач";
            sheet.Cell(3, 1).Value = 3;
        });

        var reader = new XlsxDataReader(stream);

        Assert.ThrowsAsync<InvalidReportFileException>(async () => await reader.ReadAsync(CancellationToken.None));
    }

    [Test]
    public void ReadAsync_WhenStreamIsCorrupted_ThrowsInvalidDataException()
    {
        var invalidBytes = Encoding.UTF8.GetBytes("not an xlsx archive");
        using var stream = new MemoryStream(invalidBytes);

        var reader = new XlsxDataReader(stream);

        Assert.ThrowsAsync<InvalidReportFileException>(async () => await reader.ReadAsync(CancellationToken.None));
    }

    private static MemoryStream CreateWorkbookStream(Action<IXLWorksheet> configureSheet)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Данные");
        configureSheet(worksheet);

        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        return stream;
    }
}