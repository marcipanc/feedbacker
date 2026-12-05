namespace feedbacker.Domain;

public class CommentCollector
{
    private static readonly HashSet<string> IgnoredPlaceholders = new(StringComparer.OrdinalIgnoreCase)
    {
        "-",
        "—",
        "–",
        "нет",
        "no",
        "none",
        "n/a"
    };

    public IReadOnlyList<CommentItem> Collect(
        IEnumerable<StudentResponse> studentResponses,
        string subjectFilter,
        string questionTitleFilter,
        string? groupFilter = null)
    {
        var filter = new StatisticFilter
        {
            SubjectFilter = subjectFilter,
            QuestionTitleFilter = questionTitleFilter,
            GroupFilter = groupFilter
        };

        return Collect(studentResponses, filter);
    }

    public IReadOnlyList<CommentItem> Collect(
        IEnumerable<StudentResponse> studentResponses,
        StatisticFilter filter)
    {
        ArgumentNullException.ThrowIfNull(studentResponses);
        ArgumentNullException.ThrowIfNull(filter);

        if (string.IsNullOrWhiteSpace(filter.SubjectFilter))
            throw new ArgumentException("Subject filter cannot be empty.", nameof(filter));

        if (string.IsNullOrWhiteSpace(filter.QuestionTitleFilter))
            throw new ArgumentException("Question title filter cannot be empty.", nameof(filter));

        var comments = new List<CommentItem>();
        foreach (var (response, subject) in ResponseFilterHelper.GetMatchingSubjects(studentResponses, filter))
        {
            var normalizedGroup = StudentGroup.TryParse(response.Group, out var parsedGroup)
                ? parsedGroup.Value
                : response.Group.Trim();

            var validComments = subject.Answers
                .Where(answer => ResponseFilterHelper.IsSameTitle(answer.QuestionTitle, filter.QuestionTitleFilter))
                .Select(answer => answer.RawValue?.Trim())
                .Where(IsMeaningfulComment)
                .Select(text => new CommentItem(subject.SubjectName, normalizedGroup, text!));

            comments.AddRange(validComments);
        }

        return comments;
    }

    private static bool IsMeaningfulComment(string? text) =>
        !string.IsNullOrWhiteSpace(text) && !IgnoredPlaceholders.Contains(text!);
}