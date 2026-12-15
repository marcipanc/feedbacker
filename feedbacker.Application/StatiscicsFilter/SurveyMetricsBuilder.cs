using feedbacker.Domain;
using feedbacker.Domain.Statistics;


namespace feedbacker.Application.StatiscicsFilter;

public class SurveyMetricsBuilder
{
    private readonly HeaderExtractor _extractor = new();

    private readonly Dictionary<string, List<string>> _groupsMap = new()
    {
        { "ФТ 201", new List<string> { "ФТ 201-1", "ФТ 201-2" } },
        { "ФТ 202", new List<string> { "ФТ 202-1", "ФТ 202-2" } },
        { "ФТ 203", new List<string> { "ФТ 203-1", "ФТ 203-2" } },
        { "ФТ 204", new List<string> { "ФТ 204-1", "ФТ 204-2" } }
    };

    public List<MetricCalculationTask> BuildTasks(IReadOnlyList<StudentResponse> responses)
    {
        var tasks = new List<MetricCalculationTask>();

        AddGlobalTasks(tasks, responses);

        var availableSubjects = responses
            .SelectMany(r => r.Subjects.Keys)
            .Distinct()
            .ToList();

        foreach (var subjectName in availableSubjects)
        {
            // Общий итог по предмету ("Всего")
            AddTasksForSubject(tasks, responses, subjectName, null);

            // Объединенные группы (нужны для Сводки)
            foreach (var group in _groupsMap)
            {
                AddTasksForSubject(tasks, responses, subjectName, group.Key);
            }

            // Для Тервера и ООП дополнительно считаем по подгруппам
            if (IsSubgroupBasedSubject(subjectName))
            {
                foreach (var subgroup in _groupsMap.Values.SelectMany(x => x))
                {
                    AddTasksForSubject(tasks, responses, subjectName, subgroup);
                }
            }
        }

        return tasks;
    }

    private static bool IsSubgroupBasedSubject(string subjectName) =>
        subjectName.Contains("Тервер", StringComparison.OrdinalIgnoreCase) ||
        subjectName.Contains("ООП", StringComparison.OrdinalIgnoreCase);

    private void AddGlobalTasks(List<MetricCalculationTask> tasks, IReadOnlyList<StudentResponse> responses)
    {
        // NPS
        var npsQuestion = _extractor.FindGlobalQuestion(responses, "Какова вероятн");
        if (npsQuestion != null)
        {
            var (subject, questionTitle) = npsQuestion.Value;

            IStatisticCalculator npsCalc = new NpsCalculator();
            tasks.Add(new MetricCalculationTask(
                npsCalc,
                new StatisticFilter
                {
                    SubjectFilter = subject,
                    QuestionTitleFilter = questionTitle
                }));
        }

        // Лучший курс
        var bestCourseQuestion = _extractor.FindGlobalQuestion(responses, "Выбери 2-4");
        if (bestCourseQuestion != null)
        {
            var (subject, questionTitle) = bestCourseQuestion.Value;
            var bestCourses = ExtractDistinctAnswers(responses, subject, questionTitle);

            foreach (var course in bestCourses)
            {
                IStatisticCalculator choiceCalc = new ChoiceShareCalculator($"Лучший курс: {course}", course);
                tasks.Add(new MetricCalculationTask(
                    choiceCalc,
                    new StatisticFilter
                    {
                        SubjectFilter = subject,
                        QuestionTitleFilter = questionTitle
                    }));
            }
        }
    }

    private static List<string> ExtractDistinctAnswers(
        IReadOnlyList<StudentResponse> responses,
        string subject,
        string questionTitle)
    {
        return responses
            .SelectMany(r => r.Subjects.TryGetValue(subject, out var s)
                ? s.Answers
                : Enumerable.Empty<QuestionAnswer>())
            .Where(a => ResponseFilterHelper.IsSameTitle(a.QuestionTitle, questionTitle))
            .SelectMany(a => (a.RawValue ?? string.Empty)
                .Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            .Select(v => v.Trim())
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private void AddTasksForSubject(
        List<MetricCalculationTask> tasks,
        IReadOnlyList<StudentResponse> responses,
        string subjectName,
        string? groupFilter)
    {
        void AddScale(string title, int index)
        {
            var header = _extractor.GetHeaderByIndex(responses, subjectName, index);
            if (header == null) return;

            IStatisticCalculator scaleCalc = new ScaleAverageCalculator($"{subjectName}: {title}", 0, 4);
            tasks.Add(new MetricCalculationTask(
                scaleCalc,
                new StatisticFilter
                {
                    GroupFilter = groupFilter,
                    SubjectFilter = subjectName,
                    QuestionTitleFilter = header
                }));
        }

        if (subjectName.Contains("Дискрет", StringComparison.OrdinalIgnoreCase))
        {
            AddScale("Полезность практик", 0);
            AddScale("Практик", 3);
        }
        else if (subjectName.Contains("Матан", StringComparison.OrdinalIgnoreCase))
        {
            AddScale("Лектор", 0);
            AddScale("Практик", 1);
        }
        else if (subjectName.Contains("Тервер", StringComparison.OrdinalIgnoreCase))
        {
            AddScale("Лектор", 0);
            AddScale("Практик", 1);
        }
        else if (subjectName.Contains("Питон", StringComparison.OrdinalIgnoreCase))
        {
            AddScale("Практик", 0);
        }
        else if (subjectName.Contains("Сети", StringComparison.OrdinalIgnoreCase))
        {
            AddScale("Полезность лекций", 0);
            AddScale("Полезность практик", 1);
            AddScale("Практик", 2);
        }
        else if (subjectName.Contains("ООП", StringComparison.OrdinalIgnoreCase))
        {
            // 0 -> Полезность лекций (онлайн-лекций), 1 -> Практик
            AddScale("Полезность лекций", 0);
            AddScale("Практик", 1);
        }
        else if (subjectName.Contains("Проект", StringComparison.OrdinalIgnoreCase))
        {
            AddScale("Полезность практик", 1);
            AddScale("Полезность лекций", 2);
            AddScale("Практик", 3);
        }
        else if (subjectName.Contains("Софт", StringComparison.OrdinalIgnoreCase))
        {
            AddScale("Лектор", 0);
            AddScale("Практик", 1);
        }
    }
}

