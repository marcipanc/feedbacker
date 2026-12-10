namespace feedbacker.Application.OutputDTO;

public sealed record SubjectSection(
    string Subject,                             
    int TotalResponses,
    SubjectTable MainTable,                         
    IReadOnlyList<SubjectTable> AdditionalTables,   
    IReadOnlyList<ChartData> Charts,              
    IReadOnlyList<SubjectComment> Comments        
);


public sealed record SubjectTable(
    IReadOnlyList<string> ColumnHeaders,           
    IReadOnlyList<SubjectGroupRow> Rows,
    SubjectGroupRow TotalRow                        
);


public sealed record SubjectGroupRow(
    string Group,
    int ResponsesCount,
    IReadOnlyDictionary<string, double?> NumericMetrics, 
    IReadOnlyDictionary<string, string?> TextMetrics     
);


public sealed record ChartData(
    string Title, 
    IReadOnlyList<DistributionItem> Items
);

public sealed record DistributionItem(
    string Option, 
    int Count, 
    double Percent
);


public sealed record SubjectComment(
    string Group,
    string? Text,
    IReadOnlyDictionary<string, string?> ExtraInfo 
);