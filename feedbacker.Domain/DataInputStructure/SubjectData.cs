namespace feedbacker.Domain;

public class SubjectData
{
    public string SubjectName { get; set; } = string.Empty;
    public List<QuestionAnswer> Answers { get; set; } = new();
}