namespace feedbacker.Application;

public sealed record GeneralCommentsSection(
    IReadOnlyList<GeneralComment> Items
);

public sealed record GeneralComment(
    string Group, 
    string Text
);
