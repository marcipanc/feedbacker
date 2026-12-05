namespace feedbacker.Domain;

public class StudentResponse
{
    public string Group { get; set; } = string.Empty;
    public Dictionary<string, SubjectData> Subjects { get; set; } = new();
}