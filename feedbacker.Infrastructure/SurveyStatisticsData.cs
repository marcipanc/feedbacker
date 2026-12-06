using feedbacker.Application;
using feedbacker.Domain;


namespace feedbacker.Infrastructure;

public sealed class SurveyStatisticsData : IStatisticsData
{
    private readonly IReadOnlyList<StudentResponse> _responses;
    private readonly IReadOnlyList<string> _warnings;

    public string SemesterName { get; }

    public IReadOnlyList<StudentResponse> Responses => _responses;

    public IReadOnlyList<string> Warnings => _warnings;

    public int RespondentCount => _responses.Count;

    public SurveyStatisticsData(
        string semesterName,
        IEnumerable<StudentResponse> responses,
        IEnumerable<string>? warnings = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(semesterName);
        ArgumentNullException.ThrowIfNull(responses);

        SemesterName = semesterName.Trim();
        _responses = responses.ToArray();
        _warnings = warnings is null
            ? Array.Empty<string>()
            : warnings
                .Where(warning => !string.IsNullOrWhiteSpace(warning))
                .Select(warning => warning.Trim())
                .ToArray();
    }
}