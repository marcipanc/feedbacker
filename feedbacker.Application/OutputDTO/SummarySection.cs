namespace feedbacker.Application.OutputDTO;

public sealed record SummarySection(
    IReadOnlyList<SubjectSummaryRow> Subjects,
    IReadOnlyList<GroupScoresRow> PractitionerByGroup,
    GroupScoresRow StreamTotal,
    IReadOnlyList<BestCourseRow> BestCourses
);

public sealed record SubjectSummaryRow(
    string Subject,
    int BestCourseVotes,
    double BestCoursePercent,
    IReadOnlyDictionary<string, double?> Scores
);

public sealed record GroupScoresRow(
    string Group, 
    int ResponsesCount,
    IReadOnlyDictionary<string, double?> ScoreBySubject
);

public sealed record BestCourseRow(
    string Subject, 
    int Votes, 
    double Percent
);