using feedbacker.Application.StatiscicsFilter;
using feedbacker.Domain;

namespace feedbacker.Application;

public class SurveyResponseNormalizer
{
    private readonly HeaderExtractor _extractor = new();

    public IReadOnlyList<StudentResponse> Normalize(IReadOnlyList<StudentResponse> responses)
    {
        var normalized = NormalizeMultiSelectAnswers(responses);
        normalized = NormalizeTerverTeachers(normalized);
        normalized = NormalizeGeneralQuestions(normalized);
        return normalized;
    }

    private IReadOnlyList<StudentResponse> NormalizeMultiSelectAnswers(
        IReadOnlyList<StudentResponse> responses)
    {
        var bestCourseQuestion = _extractor.FindGlobalQuestion(responses, "Выбери 2-4");
        if (bestCourseQuestion == null)
            return responses;

        var (targetSubject, targetQuestionTitle) = bestCourseQuestion.Value;
        var normalized = new List<StudentResponse>(responses.Count);

        foreach (var response in responses)
        {
            var clonedSubjects = new Dictionary<string, SubjectData>(StringComparer.Ordinal);

            foreach (var (subjectName, subjectData) in response.Subjects)
            {
                var clonedAnswers = new List<QuestionAnswer>();

                foreach (var answer in subjectData.Answers)
                {
                    if (subjectName == targetSubject &&
                        ResponseFilterHelper.IsSameTitle(answer.QuestionTitle, targetQuestionTitle) &&
                        !string.IsNullOrWhiteSpace(answer.RawValue))
                    {
                        var parts = answer.RawValue.Split(
                            new[] { ',', ';', '\n' },
                            StringSplitOptions.RemoveEmptyEntries);

                        foreach (var part in parts)
                        {
                            var trimmed = part.Trim();
                            if (!string.IsNullOrEmpty(trimmed))
                            {
                                clonedAnswers.Add(new QuestionAnswer
                                {
                                    QuestionTitle = answer.QuestionTitle,
                                    RawValue = trimmed
                                });
                            }
                        }
                    }
                    else
                    {
                        clonedAnswers.Add(new QuestionAnswer
                        {
                            QuestionTitle = answer.QuestionTitle,
                            RawValue = answer.RawValue
                        });
                    }
                }

                clonedSubjects[subjectName] = new SubjectData
                {
                    SubjectName = subjectData.SubjectName,
                    Answers = clonedAnswers
                };
            }

            normalized.Add(new StudentResponse
            {
                Group = response.Group,
                Subjects = clonedSubjects
            });
        }

        return normalized;
    }

    private IReadOnlyList<StudentResponse> NormalizeTerverTeachers(
        IReadOnlyList<StudentResponse> responses)
    {
        var normalized = new List<StudentResponse>(responses.Count);

        foreach (var response in responses)
        {
            var clonedSubjects = new Dictionary<string, SubjectData>(StringComparer.Ordinal);

            foreach (var (subjectName, subjectData) in response.Subjects)
            {
                if (!subjectName.Contains("Тервер", StringComparison.OrdinalIgnoreCase))
                {
                    clonedSubjects[subjectName] = subjectData;
                    continue;
                }

                var clonedAnswers = new List<QuestionAnswer>();
                for (var i = 0; i < subjectData.Answers.Count; i++)
                {
                    var answer = subjectData.Answers[i];
                    string title;

                    if (i == 0)
                        title = answer.QuestionTitle; 
                    else if (i % 2 == 1)
                        title = "Практик 1";
                    else
                        title = "Практик 2";

                    clonedAnswers.Add(new QuestionAnswer
                    {
                        QuestionTitle = title,
                        RawValue = answer.RawValue
                    });
                }

                clonedSubjects[subjectName] = new SubjectData
                {
                    SubjectName = subjectData.SubjectName,
                    Answers = clonedAnswers
                };
            }

            normalized.Add(new StudentResponse
            {
                Group = response.Group,
                Subjects = clonedSubjects
            });
        }

        return normalized;
    }

    private IReadOnlyList<StudentResponse> NormalizeGeneralQuestions(
        IReadOnlyList<StudentResponse> responses)
    {
        var normalized = new List<StudentResponse>(responses.Count);

        foreach (var response in responses)
        {
            var clonedSubjects = new Dictionary<string, SubjectData>(StringComparer.Ordinal);
            var generalAnswers = new List<QuestionAnswer>();

            foreach (var (subjectName, subjectData) in response.Subjects)
            {
                var hasGlobalQuestions = subjectData.Answers.Any(a =>
                    a.QuestionTitle != null &&
                    (a.QuestionTitle.Contains("Какова вероятн", StringComparison.OrdinalIgnoreCase) ||
                     a.QuestionTitle.Contains("Выбери 2-4", StringComparison.OrdinalIgnoreCase)));

                if (!hasGlobalQuestions)
                {
                    clonedSubjects[subjectName] = subjectData;
                    continue;
                }

                var keptAnswers = new List<QuestionAnswer>();
                var passedGlobal = false;

                foreach (var answer in subjectData.Answers)
                {
                    var isNpsOrBest = answer.QuestionTitle != null &&
                        (answer.QuestionTitle.Contains("Какова вероятн", StringComparison.OrdinalIgnoreCase) ||
                         answer.QuestionTitle.Contains("Выбери 2-4", StringComparison.OrdinalIgnoreCase));

                    if (isNpsOrBest)
                    {
                        passedGlobal = true;
                        generalAnswers.Add(answer);
                        continue;
                    }

                    if (passedGlobal &&
                        answer.QuestionTitle != null &&
                        answer.QuestionTitle.Contains("Свободный", StringComparison.OrdinalIgnoreCase))
                    {
                        generalAnswers.Add(new QuestionAnswer
                        {
                            QuestionTitle = "Общий свободный комментарий",
                            RawValue = answer.RawValue
                        });
                        continue;
                    }

                    keptAnswers.Add(answer);
                }

                if (keptAnswers.Count > 0)
                {
                    clonedSubjects[subjectName] = new SubjectData
                    {
                        SubjectName = subjectData.SubjectName,
                        Answers = keptAnswers
                    };
                }
            }

            if (generalAnswers.Count > 0)
            {
                if (!clonedSubjects.TryGetValue("General", out var generalSubject))
                {
                    generalSubject = new SubjectData { SubjectName = "General" };
                    clonedSubjects["General"] = generalSubject;
                }

                generalSubject.Answers.AddRange(generalAnswers);
            }

            normalized.Add(new StudentResponse
            {
                Group = response.Group,
                Subjects = clonedSubjects
            });
        }

        return normalized;
    }
}