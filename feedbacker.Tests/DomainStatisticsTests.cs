using feedbacker.Domain;

namespace Tests;

public class DomainStatisticsTests
{
    [Test]
    public void StudentGroup_NormalizesSpaceAndHyphen()
    {
        var fromSpace = new StudentGroup("  Р¤Рў 101-1 ");
        var fromHyphen = new StudentGroup("Р¤Рў-101-1");

        Assert.That(fromSpace.Value, Is.EqualTo("Р¤Рў-101-1"));
        Assert.That(fromSpace, Is.EqualTo(fromHyphen));
    }

    [Test]
    public void ScaleAverageCalculator_IgnoresEmptyAnswers_AndMatchesNormalizedGroup()
    {
        var responses = new List<StudentResponse>
        {
            CreateResponse("Р¤Рў 201-1", "РњР°С‚Р°РЅ", ("Р›РµРєС‚РѕСЂ", "4")),
            CreateResponse("Р¤Рў-201-1", "РњР°С‚Р°РЅ", ("Р›РµРєС‚РѕСЂ", "3")),
            CreateResponse("Р¤Рў-201-1", "РњР°С‚Р°РЅ", ("Р›РµРєС‚РѕСЂ", null)),
            CreateResponse("Р¤Рў-201-1", "РњР°С‚Р°РЅ", ("Р›РµРєС‚РѕСЂ", "   ")),
            CreateResponse("Р¤Рў-201-2", "РњР°С‚Р°РЅ", ("Р›РµРєС‚РѕСЂ", "0"))
        };

        var calculator = new ScaleAverageCalculator("РћС†РµРЅРєР° Р»РµРєС‚РѕСЂР°", 0, 4);
        var filter = new StatisticFilter
        {
            GroupFilter = "Р¤Рў-201-1",
            SubjectFilter = "РњР°С‚Р°РЅ",
            QuestionTitleFilter = "Р›РµРєС‚РѕСЂ"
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
            CreateResponse("Р¤Рў-201-1", "Р”Рњ", ("Р›РµРєС‚РѕСЂ", "4"), ("РЈРіР»СѓР±Р»РµРЅРєР°", "+")),
            CreateResponse("Р¤Рў-201-1", "Р”Рњ", ("Р›РµРєС‚РѕСЂ", "2"), ("РЈРіР»СѓР±Р»РµРЅРєР°", null))
        };

        var calculator = new ScaleAverageCalculator("РћС†РµРЅРєР° Р»РµРєС‚РѕСЂР° (СѓРіР»СѓР±)", 0, 4);
        var filter = new StatisticFilter
        {
            SubjectFilter = "Р”Рњ",
            QuestionTitleFilter = "Р›РµРєС‚РѕСЂ",
            RequiredAnswerTitle = "РЈРіР»СѓР±Р»РµРЅРєР°",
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
            CreateResponse("Р¤Рў-201-1", "Р”Рњ", ("РџСЂР°РєС‚РёРє", null))
        };

        var calculator = new ScaleAverageCalculator("РћС†РµРЅРєР° РїСЂР°РєС‚РёРєР°", 0, 4);
        var filter = new StatisticFilter
        {
            GroupFilter = "Р¤Рў-201-1",
            SubjectFilter = "Р”Рњ",
            QuestionTitleFilter = "РџСЂР°РєС‚РёРє"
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
            CreateResponse("Р¤Рў-201-1", "Р”Рњ", ("Р›РµРєС‚РѕСЂ", "5"))
        };

        var calculator = new ScaleAverageCalculator("РћС†РµРЅРєР° Р»РµРєС‚РѕСЂР°", 0, 4);
        var filter = new StatisticFilter
        {
            SubjectFilter = "Р”Рњ",
            QuestionTitleFilter = "Р›РµРєС‚РѕСЂ"
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => calculator.Calculate(responses, filter));
    }

    [Test]
    public void NpsCalculator_CalculatesPromotersMinusDetractors()
    {
        var responses = new List<StudentResponse>
        {
            CreateResponse("Р¤Рў-201-1", "РћР±С‰РµРµ", ("NPS", "10")),
            CreateResponse("Р¤Рў-201-1", "РћР±С‰РµРµ", ("NPS", "9")),
            CreateResponse("Р¤Рў-201-2", "РћР±С‰РµРµ", ("NPS", "8")),
            CreateResponse("Р¤Рў-201-2", "РћР±С‰РµРµ", ("NPS", "5"))
        };

        var calculator = new NpsCalculator();
        var filter = new StatisticFilter
        {
            SubjectFilter = "РћР±С‰РµРµ",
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
            CreateResponse("Р¤Рў-201-1", "РћР±С‰РµРµ", ("Р›СѓС‡С€РёР№ РєСѓСЂСЃ", "РњР°С‚Р°РЅ, РћРћРџ, РЎРµС‚Рё")),
            CreateResponse("Р¤Рў-201-1", "РћР±С‰РµРµ", ("Р›СѓС‡С€РёР№ РєСѓСЂСЃ", "РўРµСЂРІРµСЂ")),
            CreateResponse("Р¤Рў-201-2", "РћР±С‰РµРµ", ("Р›СѓС‡С€РёР№ РєСѓСЂСЃ", "РћРћРџ")),
            CreateResponse("Р¤Рў-201-2", "РћР±С‰РµРµ", ("Р›СѓС‡С€РёР№ РєСѓСЂСЃ", null))
        };

        var calculator = new ChoiceShareCalculator("Р›СѓС‡С€РёР№ РєСѓСЂСЃ %", "РћРћРџ");
        var filter = new StatisticFilter
        {
            SubjectFilter = "РћР±С‰РµРµ",
            QuestionTitleFilter = "Р›СѓС‡С€РёР№ РєСѓСЂСЃ"
        };

        var result = calculator.Calculate(responses, filter);

        Assert.That(result.ResponsesCount, Is.EqualTo(2));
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