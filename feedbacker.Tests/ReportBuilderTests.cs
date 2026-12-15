using FakeItEasy;
using feedbacker.Application;
using feedbacker.Domain;

namespace Tests;

public class SurveyReportBuilderTests
{
    [Test]
    public void Build_ThrowsArgumentNullException_WhenResponsesIsNull()
    {
        var builder = new SurveyReportBuilder();

        Assert.Throws<ArgumentNullException>(() => builder.Build(null!));
    }

    [Test]
    public void Build_ReturnsEmptyReport_WhenNoResponses()
    {
        var builder = new SurveyReportBuilder();
        var responses = Array.Empty<StudentResponse>();

        var report = builder.Build(responses);

        Assert.That(report.Info.TotalResponses, Is.EqualTo(0));
        Assert.That(report.Subjects, Is.Empty);
        Assert.That(report.GeneralComments.Items, Is.Empty);
        Assert.That(report.Summary.StreamTotal.ResponsesCount, Is.EqualTo(0));
    }

    [Test]
    public void Build_CreatesSubjectSection_ForSubjectWithAnswers()
    {
        var responses = new List<StudentResponse>
        {
            CreateFakeResponse("ФТ 201-1",
                ("Матан", new[]
                {
                    ("Хотел бы еще встретиться с лектором", "4"),
                    ("Хотел бы еще встретиться с практиком", "3")
                }))
        };

        var builder = new SurveyReportBuilder();
        var report = builder.Build(responses);

        Assert.That(report.Info.Semester, Is.EqualTo("3 семестр 2025-2026"));
        Assert.That(report.Subjects.Select(s => s.Subject), Does.Contain("Матан"));

        var section = report.Subjects.Single(s => s.Subject == "Матан");
        Assert.That(section.TotalResponses, Is.EqualTo(1));
    }

    [Test]
    public void Build_ExtractsGeneralQuestionsAndComments()
    {
        var responses = new List<StudentResponse>
        {
            CreateFakeResponse("ФТ 201-1",
                ("Софт-скиллы", new[]
                {
                    ("Лектор", "4"),
                    ("Практик", "4"),
                    ("Какова вероятность, что вы порекомендуете знакомым старшеклассникам поступить на ФИИТ?", "9"),
                    ("Выбери 2-4 самых любимых курса в семестре", "Дискретная мат, Математически"),
                    ("Свободный комментарий", "Общий коммент")
                }))
        };

        var builder = new SurveyReportBuilder();
        var report = builder.Build(responses);

        Assert.That(report.Subjects.Select(s => s.Subject), Does.Not.Contain("General"));
        Assert.That(report.GeneralComments.Items, Has.Count.EqualTo(1));
        Assert.That(report.GeneralComments.Items[0].Text, Is.EqualTo("Общий коммент"));
        Assert.That(report.Nps.Distribution[9], Is.EqualTo(1));
        Assert.That(report.Summary.BestCourses.Select(b => b.Subject),
            Is.EquivalentTo(new[] { "Дискретная мат", "Математически" }));
    }

    [Test]
    public void Build_UsesSubgroupsForTerverAndCombinedGroupsForOthers()
    {
        var responses = new List<StudentResponse>
        {
            CreateFakeResponse("ФТ 201-1",
                ("Тервер", new[]
                {
                    ("Лектор", "4"),
                    ("Вопрос 1", "3"),
                    ("Вопрос 2", "4")
                }),
                ("Матан", new[]
                {
                    ("Хотел бы еще встретиться с лектором", "4"),
                    ("Хотел бы еще встретиться с практиком", "3")
                }))
        };

        var builder = new SurveyReportBuilder();
        var report = builder.Build(responses);

        var terver = report.Subjects.Single(s => s.Subject == "Тервер");
        Assert.That(terver.MainTable.Rows.Select(r => r.Group), Does.Contain("ФТ 201-1"));
        Assert.That(terver.MainTable.Rows.Select(r => r.Group), Does.Not.Contain("ФТ 201"));

        var terverRow = terver.MainTable.Rows.Single(r => r.Group == "ФТ 201-1");
        Assert.That(terverRow.TextMetrics["Практик 1"], Is.EqualTo("Имя Фамилия"));
        Assert.That(terverRow.TextMetrics["Практик 2"], Is.EqualTo("Имя Фамилия"));

        var math = report.Subjects.Single(s => s.Subject == "Матан");
        Assert.That(math.MainTable.Rows.Select(r => r.Group), Does.Contain("ФТ 201"));
        Assert.That(math.MainTable.Rows.Select(r => r.Group), Does.Not.Contain("ФТ 201-1"));
    }

    [Test]
    public void Build_CollectsSubjectComments()
    {
        var responses = new List<StudentResponse>
        {
            CreateFakeResponse("ФТ 201-1",
                ("Проект 2", new[]
                {
                    ("Полезность лекций", "4"),
                    ("Полезность практик", "4"),
                    ("Хотел бы еще 1", "3"),
                    ("Хотел бы еще 2", "3"),
                    ("Расскажи про свои впечатления от занятий с преподавателем", "хахаха"),
                    ("Свободный комментарий", "люблю тервер")
                }))
        };

        var builder = new SurveyReportBuilder();
        var report = builder.Build(responses);

        var section = report.Subjects.Single(s => s.Subject == "Проект 2");

        Assert.That(section.Comments, Has.Count.EqualTo(2));

        Assert.That(
            section.Comments.Any(c => c.Text == "люблю тервер"),
            Is.True);

        Assert.That(
            section.Comments.Any(c =>
                c.ExtraInfo.ContainsKey("Расскажи про свои впечатления от занятий с преподавателем") &&
                c.ExtraInfo.Values.Contains("хахаха")),
            Is.True);
    }

    private static StudentResponse CreateFakeResponse(
        string group,
        params (string SubjectName, (string Title, string Value)[] Answers)[] subjects)
    {
        var response = A.Fake<StudentResponse>();
        response.Group = group;
        response.Subjects = subjects.ToDictionary(
            s => s.SubjectName,
            s => new SubjectData
            {
                SubjectName = s.SubjectName,
                Answers = s.Answers
                    .Select(a => new QuestionAnswer
                    {
                        QuestionTitle = a.Title,
                        RawValue = a.Value
                    })
                    .ToList()
            });

        return response;
    }
}