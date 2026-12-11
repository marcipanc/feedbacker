namespace feedbacker.Application;

public sealed record ReportInfo(
    string Semester,        
    int TotalResponses,       
    double ScaleMin,       
    double ScaleMax          
);