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
        ArgumentNullException.ThrowIfNull(studentResponses);

        if (string.IsNullOrWhiteSpace(subjectFilter))
            throw new ArgumentException("Subject filter cannot be empty.", nameof(subjectFilter));

        if (string.IsNullOrWhiteSpace(questionTitleFilter))
            throw new ArgumentException("Question title filter cannot be empty.", nameof(questionTitleFilter));

        var comments = new List<CommentItem>();
        foreach (var response in ResponseFilterHelper.FilterByGroup(studentResponses, groupFilter))
        {
            var subject = FindSubject(response, subjectFilter);
            if (subject is null)
                continue;

            var normalizedGroup = StudentGroup.TryParse(response.Group, out var parsedGroup)
                ? parsedGroup.Value
                : response.Group.Trim();

            var validComments = subject.Answers
                .Where(answer => IsSameTitle(answer.QuestionTitle, questionTitleFilter))
                .Select(answer => answer.RawValue?.Trim())
                .Where(text => IsMeaningfulComment(text))
                .Select(text => new CommentItem(subject.SubjectName, normalizedGroup, text!));

            comments.AddRange(validComments);
        }

        return comments;
    }

    private static SubjectData? FindSubject(StudentResponse response, string subjectFilter)
    {
        if (response.Subjects.TryGetValue(subjectFilter, out var directMatch))
            return directMatch;

        return response.Subjects.Values
            .FirstOrDefault(subject => IsSameTitle(subject.SubjectName, subjectFilter));
    }

    private static bool IsMeaningfulComment(string? text) =>
        !string.IsNullOrWhiteSpace(text) && !IgnoredPlaceholders.Contains(text);

    private static bool IsSameTitle(string left, string right) =>
        string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);
}