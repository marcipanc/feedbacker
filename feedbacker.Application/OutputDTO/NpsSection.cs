namespace feedbacker.Application.OutputDTO;

public sealed record NpsSection(
    string Question,                 
    int TotalResponses,             
    IReadOnlyList<int> Distribution, 
    double? Value                    
);