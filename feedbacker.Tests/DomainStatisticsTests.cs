using feedbacker.Domain;

namespace Tests;

public class DomainStatisticsTests
{
    [Test]
    public void StudentGroup_NormalizesSpaceHyphenAndCase()
    {
        var fromLowerSpace = new StudentGroup("  фт 101-1 ");
        var fromUpperHyphen = new StudentGroup("ФТ-101-1");

        Assert.That(fromLowerSpace.Value, Is.EqualTo("ФТ-101-1"));
        Assert.That(fromLowerSpace, Is.EqualTo(fromUpperHyphen));
    }

    [Test]
    public void ScaleAverageCalculator_IgnoresEmptyAnswers_AndMatchesNormalizedGroup()
    {
        var responses = new List<StudentResponse>
        {
            CreateResponse("ФТ 201-1", "Матан", ("Лектор", "4")),
            CreateResponse("ФТ-201-1", "Матан", ("Лектор", "3")),
            CreateResponse("ФТ-201-1", "Матан", ("Лектор", null)),
            CreateResponse("ФТ-201-1", "Матан", ("Лектор", "   ")),
            CreateResponse("ФТ-201-2", "Матан", ("Лектор", "0"))
        };

        var calculator = new ScaleAverageCalculator("Оценка лектора", 0, 4);
        var filter = new StatisticFilter
        {
            GroupFilter = "ФТ-201-1",
            SubjectFilter = "Матан",
            QuestionTitleFilter = "Лектор"
        };

        var result = calculator.Calculate(responses, filter);

        Assert.That(result.ResponsesCount, Is.EqualTo(2));
        Assert.That(result.Value, Is.EqualTo(3.5));
    }

    [Test]
    public void ScaleAverageCalculator_WhenNoAnswers_ReturnsNullWithoutDivisionByZero()
    {
        var responses = new List<StudentResponse>
        {
            CreateResponse("ФТ-201-1", "ДМ", ("Практик", null))
        };

        var calculator = new ScaleAverageCalculator("Оценка практика", 0, 4);
        var filter = new StatisticFilter
        {
            GroupFilter = "ФТ-201-1",
            SubjectFilter = "ДМ",
            QuestionTitleFilter = "Практик"
        };

        var result = calculator.Calculate(responses, filter);

        Assert.That(result.ResponsesCount, Is.EqualTo(0));
        Assert.That(result.Value, Is.Null);
    }

    [Test]
    public void ScaleAverageCalculator_WhenScoreOutOfRange_ThrowsArgumentOutOfRangeException()
    {
        var responses = new List<StudentResponse>
        {
            CreateResponse("ФТ-201-1", "ДМ", ("Лектор", "5"))
        };

        var calculator = new ScaleAverageCalculator("Оценка лектора", 0, 4);
        var filter = new StatisticFilter
        {
            SubjectFilter = "ДМ",
            QuestionTitleFilter = "Лектор"
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => calculator.Calculate(responses, filter));
    }

    [Test]
    public void ScaleAverageCalculator_FiltersByConditionalAnswer()
    {
        var responses = new List<StudentResponse>
        {
            CreateResponse("ФТ-201-1", "ДМ", ("Углублёнка", "+"), ("Практик", "4")),
            CreateResponse("ФТ-201-1", "ДМ", ("Углублёнка", "+"), ("Практик", "3")),
            CreateResponse("ФТ-201-1", "ДМ", ("Углублёнка", ""), ("Практик", "1"))
        };

        var calculator = new ScaleAverageCalculator("Практик углублёнки", 0, 4);
        var filter = new StatisticFilter
        {
            SubjectFilter = "ДМ",
            QuestionTitleFilter = "Практик",
            RequiredAnswerTitle = "Углублёнка",
            RequiredAnswerValue = "+"
        };

        var result = calculator.Calculate(responses, filter);

        Assert.That(result.ResponsesCount, Is.EqualTo(2));
        Assert.That(result.Value, Is.EqualTo(3.5));
    }

    [Test]
    public void NpsCalculator_CalculatesPromotersMinusDetractors()
    {
        var responses = new List<StudentResponse>
        {
            CreateResponse("ФТ-201-1", "Общее", ("NPS", "10")),
            CreateResponse("ФТ-201-1", "Общее", ("NPS", "9")),
            CreateResponse("ФТ-201-2", "Общее", ("NPS", "8")),
            CreateResponse("ФТ-201-2", "Общее", ("NPS", "5"))
        };

        var calculator = new NpsCalculator();
        var filter = new StatisticFilter
        {
            SubjectFilter = "Общее",
            QuestionTitleFilter = "NPS"
        };

        var result = calculator.Calculate(responses, filter);

        Assert.That(result.ResponsesCount, Is.EqualTo(4));
        Assert.That(result.Value, Is.EqualTo(25.0));
    }

    [Test]
    public void ChoiceShareCalculator_CalculatesPercentageOfTotalRespondents()
    {
        var responses = new List<StudentResponse>
        {
            CreateResponse("ФТ-201-1", "Общее", ("Лучший курс", "Матан, ООП, Сети")),
            CreateResponse("ФТ-201-1", "Общее", ("Лучший курс", "Тервер")),
            CreateResponse("ФТ-201-2", "Общее", ("Лучший курс", "ООП")),
            CreateResponse("ФТ-201-2", "Общее", ("Лучший курс", null))
        };

        var calculator = new ChoiceShareCalculator("Лучший курс %", "ООП");
        var filter = new StatisticFilter
        {
            SubjectFilter = "Общее",
            QuestionTitleFilter = "Лучший курс"
        };

        var result = calculator.Calculate(responses, filter);

        Assert.That(result.ResponsesCount, Is.EqualTo(2));
        Assert.That(result.Value, Is.EqualTo(50.0));
    }

    [Test]
    public void ChoiceShareCalculator_WithConditionalFilter_UsesFilteredRespondentsAsDenominator()
    {
        var responses = new List<StudentResponse>
        {
            CreateResponse("ФТ-201-1", "ДМ", ("Углублёнка", "+"), ("Формат", "Очно")),
            CreateResponse("ФТ-201-1", "ДМ", ("Углублёнка", "+"), ("Формат", "Онлайн")),
            CreateResponse("ФТ-201-1", "ДМ", ("Углублёнка", ""), ("Формат", "Очно"))
        };

        var calculator = new ChoiceShareCalculator("Доля очного формата", "Очно");
        var filter = new StatisticFilter
        {
            SubjectFilter = "ДМ",
            QuestionTitleFilter = "Формат",
            RequiredAnswerTitle = "Углублёнка",
            RequiredAnswerValue = "+"
        };

        var result = calculator.Calculate(responses, filter);

        Assert.That(result.ResponsesCount, Is.EqualTo(1));
        Assert.That(result.Value, Is.EqualTo(50.0));
    }

    [Test]
    public void CommentCollector_FiltersPlaceholders_AndNormalizesGroup()
    {
        var responses = new List<StudentResponse>
        {
            CreateResponse("ФТ 201-1", "Матан", ("Комментарий", "Отличные лекции!")),
            CreateResponse("ФТ-201-1", "Матан", ("Комментарий", "-")),
            CreateResponse("ФТ-201-1", "Матан", ("Комментарий", "Нет")),
            CreateResponse("ФТ-201-1", "Матан", ("Комментарий", "   "))
        };

        var collector = new CommentCollector();
        var comments = collector.Collect(responses, "Матан", "Комментарий");

        Assert.That(comments, Has.Count.EqualTo(1));
        Assert.That(comments[0].GroupName, Is.EqualTo("ФТ-201-1"));
        Assert.That(comments[0].Text, Is.EqualTo("Отличные лекции!"));
    }

    [Test]
    public void CommentCollector_WithStatisticFilter_FiltersByCondition()
    {
        var responses = new List<StudentResponse>
        {
            CreateResponse("ФТ-201-1", "Матан", ("Практик", "Пьянков"), ("Комментарий", "Супер разбор задач")),
            CreateResponse("ФТ-201-1", "Матан", ("Практик", "Симонов"), ("Комментарий", "Быстрый темп"))
        };

        var collector = new CommentCollector();
        var filter = new StatisticFilter
        {
            SubjectFilter = "Матан",
            QuestionTitleFilter = "Комментарий",
            RequiredAnswerTitle = "Практик",
            RequiredAnswerValue = "Пьянков"
        };

        var comments = collector.Collect(responses, filter);

        Assert.That(comments, Has.Count.EqualTo(1));
        Assert.That(comments[0].Text, Is.EqualTo("Супер разбор задач"));
    }

    [Test]
    public void SurveyStatisticsRunner_RunsMultipleTasks()
    {
        var responses = new List<StudentResponse>
        {
            CreateResponse("ФТ-201-1", "Матан", ("Лектор", "4"), ("NPS", "10")),
            CreateResponse("ФТ-201-1", "Матан", ("Лектор", "2"), ("NPS", "6"))
        };

        var runner = new SurveyStatisticsRunner();
        var tasks = new List<MetricCalculationTask>
        {
            new(new ScaleAverageCalculator("Лектор", 0, 4), new StatisticFilter { SubjectFilter = "Матан", QuestionTitleFilter = "Лектор" }),
            new(new NpsCalculator(), new StatisticFilter { SubjectFilter = "Матан", QuestionTitleFilter = "NPS" })
        };

        var results = runner.CalculateAll(responses, tasks);

        Assert.That(results, Has.Count.EqualTo(2));
        Assert.That(results[0].Value, Is.EqualTo(3.0));
        Assert.That(results[1].Value, Is.EqualTo(0.0));
    }

    private static StudentResponse CreateResponse(
        string group,
        string subjectName,
        params (string QuestionTitle, string? RawValue)[] answers)
    {
        var questionAnswers = answers
            .Select(answer => new QuestionAnswer
            {
                QuestionTitle = answer.QuestionTitle,
                RawValue = answer.RawValue
            })
            .ToList();

        return new StudentResponse
        {
            Group = group,
            Subjects = new Dictionary<string, SubjectData>
            {
                [subjectName] = new SubjectData
                {
                    SubjectName = subjectName,
                    Answers = questionAnswers
                }
            }
        };
    }
}