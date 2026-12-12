using feedbacker.Domain;
using feedbacker.Domain.Statistics;
using feedbacker.Application.StatiscicsFilter;

namespace feedbacker.Application.Builders;

public class CommentTaskBuilder
{
    private readonly HeaderExtractor _extractor = new();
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
        var availableSubjects = responses
            .SelectMany(r => r.Subjects.Keys)
            .Distinct()
            .ToList();

        foreach (var subjectName in availableSubjects)
        {
            var commentHeader = _extractor.FindHeader(responses, subjectName, "Свободный") 
                             ?? _extractor.FindHeader(responses, subjectName, "Расскажи");

            if (commentHeader == null)
                continue; 
            tasks.Add(new CommentTask(
                _collector,
                new StatisticFilter 
                { 
                    SubjectFilter = subjectName, 
                    QuestionTitleFilter = commentHeader,
                    GroupFilters = null 
                }
            ));
            foreach (var group in _groupsMap)
            {
                tasks.Add(new CommentTask(
                    _collector,
                    new StatisticFilter 
                    { 
                        SubjectFilter = subjectName, 
                        QuestionTitleFilter = commentHeader,
                        GroupFilters = group.Value
                    }
                ));
            }
        }

        return tasks;
    }
}