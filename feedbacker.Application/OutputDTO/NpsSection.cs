namespace feedbacker.Application;

public sealed record NpsSection(
    string Question,                 
    int TotalResponses,             
    IReadOnlyList<int> Distribution, 
    double? Value                    
);