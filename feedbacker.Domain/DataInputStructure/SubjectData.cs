namespace feedbacker.Domain;

public class SubjectData
{
    public string SubjectName { get; set; }
    public List<QuestionAnswer> Answers { get; set; } = new();
}
