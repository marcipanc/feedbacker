namespace feedbacker.Application.OutputDTO;

public sealed record SurveyReport(
    ReportInfo Info,                              
    SummarySection Summary,                      
    IReadOnlyList<SubjectSection> Subjects,       
    GeneralCommentsSection GeneralComments,       
    NpsSection Nps                             
);