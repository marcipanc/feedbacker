using feedbacker.Domain;

namespace feedbacker.Application;

public class SurveyGroups
{
    public Dictionary<string, List<string>> GroupsMap { get; } = new()
    {
        { "ФТ 201", new List<string> { "ФТ 201-1", "ФТ 201-2" } },
        { "ФТ 202", new List<string> { "ФТ 202-1", "ФТ 202-2" } },
        { "ФТ 203", new List<string> { "ФТ 203-1", "ФТ 203-2" } },
        { "ФТ 204", new List<string> { "ФТ 204-1", "ФТ 204-2" } }
    };

    public static bool IsSubgroupBasedSubject(string subjectName) =>
        subjectName.Contains("Тервер", StringComparison.OrdinalIgnoreCase) ||
        subjectName.Contains("ООП", StringComparison.OrdinalIgnoreCase);

    public bool IsSubgroupName(string groupName) =>
        GroupsMap.Values.SelectMany(x => x)
            .Any(s => string.Equals(s, groupName, StringComparison.OrdinalIgnoreCase));

    public bool IsCombinedGroupName(string groupName) =>
        GroupsMap.Keys.Any(k => string.Equals(k, groupName, StringComparison.OrdinalIgnoreCase));

    public bool MatchesGroup(StudentResponse response, string? groupFilter)
    {
        var patterns = ExpandGroupPatterns(groupFilter).ToList();
        if (patterns.Count == 0)
            return true;

        if (StudentGroup.TryParse(response.Group, out var parsed))
            return patterns.Any(p => parsed.MatchesFilter(p));

        return patterns.Any(p => response.Group.Contains(p, StringComparison.OrdinalIgnoreCase));
    }

    public IEnumerable<string> ExpandGroupPatterns(string? groupFilter)
    {
        if (string.IsNullOrWhiteSpace(groupFilter))
            return Enumerable.Empty<string>();

        if (GroupsMap.TryGetValue(groupFilter, out var subgroups))
            return subgroups;

        return groupFilter.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    public int CountResponsesForSubject(
        IReadOnlyList<StudentResponse> responses,
        string subject,
        string? groupFilter)
    {
        return responses.Count(r =>
            MatchesGroup(r, groupFilter) &&
            r.Subjects.TryGetValue(subject, out var subjectData) &&
            subjectData.Answers.Any(a => !string.IsNullOrWhiteSpace(a.RawValue)));
    }

    public int CountResponsesForGroup(
        IReadOnlyList<StudentResponse> responses,
        string groupFilter)
    {
        return responses.Count(r =>
            MatchesGroup(r, groupFilter) &&
            r.Subjects.Values.Any(s => s.Answers.Any(a => !string.IsNullOrWhiteSpace(a.RawValue))));
    }
}