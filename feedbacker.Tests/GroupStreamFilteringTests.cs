using NUnit.Framework;
using feedbacker.Domain;

namespace Tests;

public class GroupStreamFilteringTests
{
    [Test]
    public void ScaleAverageCalculator_FiltersBySingleSubgroup()
    {
        var responses = new List<StudentResponse>
        {
            CreateResponse("фт-101-1", "ДМ", ("Лектор", "4")),
            CreateResponse("ФТ-101-2", "ДМ", ("Лектор", "1")),
            CreateResponse("ФТ-102-1", "ДМ", ("Лектор", "1"))
        };

        var calculator = new ScaleAverageCalculator("ДМ: Лектор (ФТ-101-1)", 0, 4);
        var filter = new StatisticFilter
        {
            GroupFilter = "ФТ-101-1",
            SubjectFilter = "ДМ",
            QuestionTitleFilter = "Лектор"
        };

        var result = calculator.Calculate(responses, filter);

        Assert.That(result.ResponsesCount, Is.EqualTo(1));
        Assert.That(result.Value, Is.EqualTo(4.0));
        Assert.That(result.GroupName, Is.EqualTo("ФТ-101-1"));
    }

    [Test]
    public void ScaleAverageCalculator_FiltersByWholeGroup_IncludingCompactNotation()
    {
        var responses = new List<StudentResponse>
        {
            CreateResponse("фт-101-1", "ДМ", ("Лектор", "4")),
            CreateResponse("ФТ 101-2", "ДМ", ("Лектор", "2")),
            CreateResponse("ФТ-103-1", "ДМ", ("Лектор", "4")),
            CreateResponse("ФТ-103-2", "ДМ", ("Лектор", "2")),
            CreateResponse("ФТ-104-1", "ДМ", ("Лектор", "0"))
        };

        var calculator = new ScaleAverageCalculator("ДМ: Лектор", 0, 4);
        var ft101Result = calculator.Calculate(responses, new StatisticFilter
        {
            GroupFilter = "ФТ-101",
            SubjectFilter = "ДМ",
            QuestionTitleFilter = "Лектор"
        });
        var ft103Result = calculator.Calculate(responses, new StatisticFilter
        {
            GroupFilter = "фт103",
            SubjectFilter = "ДМ",
            QuestionTitleFilter = "Лектор"
        });

        Assert.That(ft101Result.ResponsesCount, Is.EqualTo(2));
        Assert.That(ft101Result.Value, Is.EqualTo(3.0));
        Assert.That(ft103Result.ResponsesCount, Is.EqualTo(2));
        Assert.That(ft103Result.Value, Is.EqualTo(3.0));
    }

    [Test]
    public void ScaleAverageCalculator_FiltersByMultipleGroups_WithoutDoubleCountingOverlaps()
    {
        var responses = new List<StudentResponse>
        {
            CreateResponse("ФТ-101-1", "ДМ", ("Лектор", "4")),
            CreateResponse("ФТ-101-2", "ДМ", ("Лектор", "4")),
            CreateResponse("ФТ-102-1", "ДМ", ("Лектор", "2")),
            CreateResponse("ФТ-103-1", "ДМ", ("Лектор", "0"))
        };

        var calculator = new ScaleAverageCalculator("ДМ: Лектор", 0, 4);
        var filter = new StatisticFilter
        {
            GroupFilters = ["ФТ-101", "ФТ-101-1", "фт102"],
            SubjectFilter = "ДМ",
            QuestionTitleFilter = "Лектор"
        };

        var result = calculator.Calculate(responses, filter);

        Assert.That(result.ResponsesCount, Is.EqualTo(3));
        Assert.That(result.Value, Is.EqualTo(3.33));
        Assert.That(result.GroupName, Is.EqualTo("ФТ-101, ФТ-101-1, фт102"));
    }

    [Test]
    public void ScaleAverageCalculator_FiltersByEntireStream_WhenNullOrStreamPrefix()
    {
        var responses = new List<StudentResponse>
        {
            CreateResponse("ФТ-101-1", "ДМ", ("Лектор", "4")),
            CreateResponse("ФТ-102-2", "ДМ", ("Лектор", "3")),
            CreateResponse("ФТ-103-1", "ДМ", ("Лектор", "2")),
            CreateResponse("ФТ-104-2", "ДМ", ("Лектор", "3"))
        };

        var calculator = new ScaleAverageCalculator("ДМ: Лектор (весь поток)", 0, 4);
        var nullFilterResult = calculator.Calculate(responses, new StatisticFilter
        {
            GroupFilter = null,
            SubjectFilter = "ДМ",
            QuestionTitleFilter = "Лектор"
        });
        var streamPrefixResult = calculator.Calculate(responses, new StatisticFilter
        {
            GroupFilter = "ФТ",
            SubjectFilter = "ДМ",
            QuestionTitleFilter = "Лектор"
        });

        Assert.That(nullFilterResult.ResponsesCount, Is.EqualTo(4));
        Assert.That(nullFilterResult.Value, Is.EqualTo(3.0));
        Assert.That(streamPrefixResult.ResponsesCount, Is.EqualTo(4));
        Assert.That(streamPrefixResult.Value, Is.EqualTo(3.0));
    }

    [Test]
    public void NpsAndChoiceShareCalculators_SupportMultiGroupFilters()
    {
        var responses = new List<StudentResponse>
        {
            CreateResponse("ФТ-101-1", "Общее", ("NPS", "10"), ("Лучший курс", "ДМ, Матан")),
            CreateResponse("ФТ-102-2", "Общее", ("NPS", "5"), ("Лучший курс", "ООП")),
            CreateResponse("ФТ-103-1", "Общее", ("NPS", "10"), ("Лучший курс", "ДМ"))
        };

        var filter = new StatisticFilter
        {
            GroupFilter = "ФТ-101, ФТ-102",
            SubjectFilter = "Общее",
            QuestionTitleFilter = "NPS"
        };

        var npsResult = new NpsCalculator().Calculate(responses, filter);
        var shareFilter = new StatisticFilter
        {
            GroupFilters = ["ФТ-101", "ФТ-102"],
            SubjectFilter = "Общее",
            QuestionTitleFilter = "Лучший курс"
        };
        var shareResult = new ChoiceShareCalculator("Доля ДМ", "ДМ").Calculate(responses, shareFilter);

        Assert.That(npsResult.ResponsesCount, Is.EqualTo(2));
        Assert.That(npsResult.Value, Is.EqualTo(0.0));
        Assert.That(shareResult.ResponsesCount, Is.EqualTo(1));
        Assert.That(shareResult.Value, Is.EqualTo(50.0));
    }

    [Test]
    public void CommentCollector_CollectsCommentsAcrossMultipleGroups()
    {
        var responses = new List<StudentResponse>
        {
            CreateResponse("фт-101-1", "ДМ", ("Комментарий", "Отличный курс")),
            CreateResponse("ФТ-102-2", "ДМ", ("Комментарий", "Много практики")),
            CreateResponse("ФТ-103-1", "ДМ", ("Комментарий", "Не должно попасть"))
        };

        var collector = new CommentCollector();
        var filter = new StatisticFilter
        {
            GroupFilters = ["ФТ-101", "ФТ-102"],
            SubjectFilter = "ДМ",
            QuestionTitleFilter = "Комментарий"
        };

        var comments = collector.Collect(responses, filter);

        Assert.That(comments, Has.Count.EqualTo(2));
        Assert.That(comments[0].GroupName, Is.EqualTo("ФТ-101-1"));
        Assert.That(comments[1].GroupName, Is.EqualTo("ФТ-102-2"));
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