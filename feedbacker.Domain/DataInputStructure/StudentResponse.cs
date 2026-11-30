namespace feedbacker.Domain;

public class StudentResponse
{
    public string Group { get; set; }
    public Dictionary<string, SubjectData> Subjects { get; set; } = new();
}
