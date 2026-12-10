namespace feedbacker.Application.OutputDTO;

public sealed record ReportInfo(
    string Semester,        
    int TotalResponses,       
    double ScaleMin,       
    double ScaleMax          
);