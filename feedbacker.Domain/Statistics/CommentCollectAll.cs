namespace feedbacker.Domain.Statistics;
public record CommentTask(CommentCollector Collector, StatisticFilter Filter);


public class CommentCollectorAll
{
    public IReadOnlyList<CommentItem> CollectAll(
        IEnumerable<StudentResponse> studentResponses,
        IEnumerable<CommentTask> tasks)
    {
        ArgumentNullException.ThrowIfNull(studentResponses);
        ArgumentNullException.ThrowIfNull(tasks);
        var materializedResponses = studentResponses.ToList();
        var allComments = new List<CommentItem>();
        foreach (var task in tasks)
        {
            var comments = task.Collector.Collect(materializedResponses, task.Filter);
            allComments.AddRange(comments);
        }

        return allComments;
    }
}