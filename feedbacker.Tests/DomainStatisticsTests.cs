using feedbacker.Domain;

namespace Tests;

public class DomainStatisticsTests
{
    [Test]
    public void StudentGroup_NormalizesSpaceAndHyphen()
    {
        var fromSpace = new StudentGroup("  ФТ 101-1 ");
        var fromHyphen = new StudentGroup("ФТ-101-1");

        Assert.That(fromSpace.Value, Is.EqualTo("ФТ-101-1"));
        Assert.That(fromSpace, Is.EqualTo(fromHyphen));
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
    public void ScaleAverageCalculator_FiltersByRequiredConditionAnswer()
    {
        var responses = new List<StudentResponse>
        {
            CreateResponse("ФТ-201-1", "ДМ", ("Лектор", "4"), ("Углубленка", "+")),
            CreateResponse("ФТ-201-1", "ДМ", ("Лектор", "2"), ("Углубленка", null))
        };

        var calculator = new ScaleAverageCalculator("Оценка лектора (углуб)", 0, 4);
        var filter = new StatisticFilter
        {
            SubjectFilter = "ДМ",
            QuestionTitleFilter = "Лектор",
            RequiredAnswerTitle = "Углубленка",
            RequiredAnswerValue = "+"
        };

        var result = calculator.Calculate(responses, filter);

        Assert.That(result.ResponsesCount, Is.EqualTo(1));
        Assert.That(result.Value, Is.EqualTo(4.0));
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

    private static StudentResponse CreateResponse(
        string group,
        string subjectName,
        params (string Title, string? Value)[] answers)
    {
        var answerList = answers
            .Select(item => new QuestionAnswer
            {
                QuestionTitle = item.Title,
                RawValue = item.Value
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
                    Answers = answerList
                }
            }
        };
    }
}