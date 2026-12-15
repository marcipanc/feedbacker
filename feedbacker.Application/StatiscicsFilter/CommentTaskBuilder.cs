using feedbacker.Domain;
using feedbacker.Domain.Statistics;

namespace feedbacker.Application.StatiscicsFilter;

public class CommentTaskBuilder
{
    private readonly CommentCollector _collector = new();

    private readonly Dictionary<string, List<string>> _groupsMap = new()
    {
        { "ФТ 201", new List<string> { "ФТ 201-1", "ФТ 201-2" } },
        { "ФТ 202", new List<string> { "ФТ 202-1", "ФТ 202-2" } },
        { "ФТ 203", new List<string> { "ФТ 203-1", "ФТ 203-2" } },
        { "ФТ 204", new List<string> { "ФТ 204-1", "ФТ 204-2" } }
    };

    public List<CommentTask> BuildTasks(IReadOnlyList<StudentResponse> responses)
    {
        var tasks = new List<CommentTask>();
        var allSubgroups = _groupsMap.Values.SelectMany(x => x).ToList();

        var availableSubjects = responses
            .SelectMany(r => r.Subjects.Keys)
            .Distinct()
            .ToList();

        foreach (var subjectName in availableSubjects)
        {
            var commentTitles = responses
                .SelectMany(r => r.Subjects.TryGetValue(subjectName, out var sd)
                    ? sd.Answers
                    : Enumerable.Empty<QuestionAnswer>())
                .Select(a => a.QuestionTitle)
                .Where(t => !string.IsNullOrWhiteSpace(t) && IsCommentTitle(t!))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (var title in commentTitles)
            {
                foreach (var subgroup in allSubgroups)
                {
                    tasks.Add(new CommentTask(
                        _collector,
                        new StatisticFilter
                        {
                            SubjectFilter = subjectName,
                            QuestionTitleFilter = title,
                            GroupFilter = subgroup
                        }));
                }
            }
        }

        return tasks;
    }

    private static bool IsCommentTitle(string title) =>
        title.Contains("Свободный", StringComparison.OrdinalIgnoreCase) ||
        title.Contains("Расскажи", StringComparison.OrdinalIgnoreCase) ||
        title.Contains("Впечатлен", StringComparison.OrdinalIgnoreCase) ||
        title.Contains("Улучшил", StringComparison.OrdinalIgnoreCase);
}