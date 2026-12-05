namespace feedbacker.Domain;

internal static class ResponseFilterHelper
{
    public static IEnumerable<StudentResponse> FilterByGroup(
        IEnumerable<StudentResponse> responses,
        string? groupFilter)
    {
        if (string.IsNullOrWhiteSpace(groupFilter))
            return responses;

        var targetGroup = new StudentGroup(groupFilter);
        return responses
            .Where(response => StudentGroup.TryParse(response.Group, out var currentGroup)
                && currentGroup == targetGroup);
    }

    public static IEnumerable<string> GetRawAnswers(
        IEnumerable<StudentResponse> responses,
        StatisticFilter context)
    {
        if (string.IsNullOrWhiteSpace(context.SubjectFilter))
            throw new ArgumentException("SubjectFilter must be specified.", nameof(context));

        if (string.IsNullOrWhiteSpace(context.QuestionTitleFilter))
            throw new ArgumentException("QuestionTitleFilter must be specified.", nameof(context));

        return FilterByGroup(responses, context.GroupFilter)
            .Select(response => FindSubject(response, context.SubjectFilter))
            .Where(subject => subject is not null)
            .Where(subject => MatchesCondition(subject!, context))
            .SelectMany(subject => subject!.Answers)
            .Where(answer => IsSameTitle(answer.QuestionTitle, context.QuestionTitleFilter))
            .Where(answer => !string.IsNullOrWhiteSpace(answer.RawValue))
            .Select(answer => answer.RawValue!.Trim());
    }

    private static SubjectData? FindSubject(StudentResponse response, string subjectFilter)
    {
        if (response.Subjects.TryGetValue(subjectFilter, out var directMatch))
            return directMatch;

        return response.Subjects.Values
            .FirstOrDefault(subject => IsSameTitle(subject.SubjectName, subjectFilter));
    }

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

    private static bool IsSameTitle(string left, string right) =>
        string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);
}