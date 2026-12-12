namespace feedbacker.Application.StatiscicsFilter;
using feedbacker.Domain;



public class HeaderExtractor
{
    public string? GetHeaderByIndex(IReadOnlyList<StudentResponse> responses, string subject, int index)
    {
        var sample = responses.FirstOrDefault(r => r.Subjects.ContainsKey(subject));
        if (sample == null || sample.Subjects[subject].Answers.Count <= index) 
            return null;
            
        return sample.Subjects[subject].Answers[index].QuestionTitle;
    }
    public string? GetGlobalHeader(IReadOnlyList<StudentResponse> responses, string keyword)
    {
        return responses.SelectMany(r => r.Subjects.Values)
            .SelectMany(s => s.Answers)
            .Select(a => a.QuestionTitle)
            .FirstOrDefault(q => q != null && q.Contains(keyword, StringComparison.OrdinalIgnoreCase));
    }

    public string? FindHeader(IReadOnlyList<StudentResponse> responses, string subject, string keyword)
    {
        var sample = responses.FirstOrDefault(r => r.Subjects.ContainsKey(subject));
        if (sample == null) return null;

        return sample.Subjects[subject].Answers
            .Select(a => a.QuestionTitle)
            .FirstOrDefault(q => q != null && q.Contains(keyword, StringComparison.OrdinalIgnoreCase));
    }
}