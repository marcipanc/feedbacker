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

    public (string Subject, string QuestionTitle)? FindGlobalQuestion(
        IReadOnlyList<StudentResponse> responses,
        string keyword)
    {
        foreach (var response in responses)
        {
            foreach (var (subjectName, subjectData) in response.Subjects)
            {
                var answer = subjectData.Answers.FirstOrDefault(a =>
                    a.QuestionTitle != null &&
                    a.QuestionTitle.Contains(keyword, StringComparison.OrdinalIgnoreCase));

                if (answer != null)
                    return (subjectName, answer.QuestionTitle);
            }
        }
        
        return null;
    }

    public string? GetGlobalHeader(IReadOnlyList<StudentResponse> responses, string keyword)
        => FindGlobalQuestion(responses, keyword)?.QuestionTitle;

    public string? FindHeader(IReadOnlyList<StudentResponse> responses, string subject, string keyword)
    {
        var sample = responses.FirstOrDefault(r => r.Subjects.ContainsKey(subject));
        if (sample == null) return null;

        return sample.Subjects[subject].Answers
            .Select(a => a.QuestionTitle)
            .FirstOrDefault(q => q != null && q.Contains(keyword, StringComparison.OrdinalIgnoreCase));
    }
}