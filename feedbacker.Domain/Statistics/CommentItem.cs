namespace feedbacker.Domain;


public sealed record CommentItem(
    string SubjectName,
    string GroupName,
    string Text,
    string QuestionTitle);