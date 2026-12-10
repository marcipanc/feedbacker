namespace feedbacker.Domain;

internal static class ResponseFilterHelper
{
    public static IEnumerable<StudentResponse> FilterByGroup(
        IEnumerable<StudentResponse> responses,
        string? groupFilter)
    {
        if (string.IsNullOrWhiteSpace(groupFilter))
            return responses;

        return FilterByGroup(responses, new StatisticFilter { GroupFilter = groupFilter });
    }

    public static IEnumerable<StudentResponse> FilterByGroup(
        IEnumerable<StudentResponse> responses,
        StatisticFilter context)
    {
        var patterns = context.GetGroupPatterns();
        if (patterns.Count == 0)
            return responses;

        return responses.Where(response =>
            StudentGroup.TryParse(response.Group, out var currentGroup)
            && patterns.Any(pattern => currentGroup.MatchesFilter(pattern)));
    }

    public static IEnumerable<(StudentResponse Response, SubjectData Subject)> GetMatchingSubjects(
        IEnumerable<StudentResponse> responses,
        StatisticFilter context)
    {
        if (string.IsNullOrWhiteSpace(context.SubjectFilter))
            throw new ArgumentException("SubjectFilter must be specified.", nameof(context));

        foreach (var response in FilterByGroup(responses, context))
        {
            var subject = FindSubject(response, context.SubjectFilter);
            if (subject is not null && MatchesCondition(subject, context))
                yield return (response, subject);
        }
    }

    public static IEnumerable<string> GetRawAnswers(
        IEnumerable<StudentResponse> responses,
        StatisticFilter context)
    {
        if (string.IsNullOrWhiteSpace(context.QuestionTitleFilter))
            throw new ArgumentException("QuestionTitleFilter must be specified.", nameof(context));

        return GetMatchingSubjects(responses, context)
            .SelectMany(entry => entry.Subject.Answers)
            .Where(answer => IsSameTitle(answer.QuestionTitle, context.QuestionTitleFilter))
            .Where(answer => !string.IsNullOrWhiteSpace(answer.RawValue))
            .Select(answer => answer.RawValue!.Trim());
    }

    internal static SubjectData? FindSubject(StudentResponse response, string subjectFilter)
    {
        if (response.Subjects.TryGetValue(subjectFilter, out var directMatch))
            return directMatch;

        return response.Subjects.Values
            .FirstOrDefault(subject => IsSameTitle(subject.SubjectName, subjectFilter));
    }

    internal static bool IsSameTitle(string left, string right) =>
        string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);

    private static bool MatchesCondition(SubjectData subject, StatisticFilter context)
    {
        if (string.IsNullOrWhiteSpace(context.RequiredAnswerTitle))
            return true;

        var expectedValue = context.RequiredAnswerValue?.Trim() ?? string.Empty;
        return subject.Answers
            .Where(answer => IsSameTitle(answer.QuestionTitle, context.RequiredAnswerTitle))
            .Any(answer => string.Equals(
                answer.RawValue?.Trim(),
                expectedValue,
                StringComparison.OrdinalIgnoreCase));
    }
}