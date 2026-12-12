using feedbacker.Domain;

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
            AddTasksForSubject(tasks, responses, subjectName, null);
            foreach (var group in _groupsMap)
            {
                AddTasksForSubject(tasks, responses, subjectName, group.Value);
            }
        }

        return tasks;
    }

    private void AddGlobalTasks(List<MetricCalculationTask> tasks, IReadOnlyList<StudentResponse> responses)
    {
        var npsTitle = _extractor.GetGlobalHeader(responses, "Какова вероятн");
        if (npsTitle != null)
        {
            IStatisticCalculator npsCalc = new NpsCalculator();
            
            tasks.Add(new MetricCalculationTask(
                npsCalc,
                new StatisticFilter { QuestionTitleFilter = npsTitle, RequiredAnswerTitle = npsTitle }
            ));
        }
        var bestCourseTitle = _extractor.GetGlobalHeader(responses, "Выбери 2-4");
        var bestCourses = new[] { "Дискретная мат", "Математически", "Протоколы инте", "Язык Python", "Теория вероятн" };
        
        if (bestCourseTitle != null)
        {
            foreach (var course in bestCourses)
            {
                IStatisticCalculator choiceCalc = new ChoiceShareCalculator($"Лучший курс: {course}", course);
                tasks.Add(new MetricCalculationTask(
                    choiceCalc,
                    new StatisticFilter
                    {
                        QuestionTitleFilter = bestCourseTitle, 
                        RequiredAnswerTitle = bestCourseTitle, 
                        RequiredAnswerValue = course                    
                    }
                ));
            }
        }
    }

    private void AddTasksForSubject(
        List<MetricCalculationTask> tasks, 
        IReadOnlyList<StudentResponse> responses, 
        string subjectName, 
        List<string>? groupFilters)
    {
        void AddScale(string title, int index)
        {
            var header = _extractor.GetHeaderByIndex(responses, subjectName, index);
            if (header != null)
            {
                IStatisticCalculator scaleCalc = new ScaleAverageCalculator($"{subjectName}: {header}", 0, 4);
                
                tasks.Add(new MetricCalculationTask(
                    scaleCalc,
                    new StatisticFilter { GroupFilters = groupFilters, SubjectFilter = subjectName, QuestionTitleFilter = header }
                ));
            }
        }
        if (subjectName.Contains("Дискрет", StringComparison.OrdinalIgnoreCase))
        {
            AddScale("Полезность курса", 0);
            AddScale("Полезность задач", 2);
            AddScale("Встретиться с практиком", 3);
        }
        else if (subjectName.Contains("Матан", StringComparison.OrdinalIgnoreCase))
        {
            AddScale("Встретиться с лектором", 0);
            AddScale("Встретиться с практиком", 1);
        }
        else if (subjectName.Contains("Тервер", StringComparison.OrdinalIgnoreCase))
        {
            AddScale("Встретиться 1", 0);
            AddScale("Встретиться 2", 1);
        }
        else if (subjectName.Contains("Питон", StringComparison.OrdinalIgnoreCase))
        {
            AddScale("Встретиться", 0);
        }
        else if (subjectName.Contains("Сети", StringComparison.OrdinalIgnoreCase))
        {
            AddScale("Полезность лекций", 0);
            AddScale("Полезность практик", 1);
            AddScale("Встретиться", 2);
        }
        else if (subjectName.Contains("ООП", StringComparison.OrdinalIgnoreCase))
        {
            AddScale("Полезность", 0);
            AddScale("Встретиться", 1);
        }
        else if (subjectName.Contains("Проект", StringComparison.OrdinalIgnoreCase))
        {
            AddScale("Полезность 1", 0);
            AddScale("Полезность 2", 1);
            AddScale("Встретиться", 2);
        }
        else if (subjectName.Contains("Софт", StringComparison.OrdinalIgnoreCase))
        {
            AddScale("Полезность", 0);
            AddScale("Встретиться с лектором", 1);
            AddScale("Встретиться с практиком", 2);
        }
    }
}
