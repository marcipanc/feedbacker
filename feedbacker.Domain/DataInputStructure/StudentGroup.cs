namespace feedbacker.Domain;

public readonly record struct StudentGroup
{
    public string Value { get; }

    public StudentGroup(string rawGroup)
    {
        if (string.IsNullOrWhiteSpace(rawGroup))
            throw new ArgumentException("Group name cannot be empty.", nameof(rawGroup));

        Value = Normalize(rawGroup);
    }

    public static bool TryParse(string? rawGroup, out StudentGroup group)
    {
        if (string.IsNullOrWhiteSpace(rawGroup))
        {
            group = default;
            return false;
        }

        group = new StudentGroup(rawGroup);
        return true;
    }

    public override string ToString() => Value;

    private static string Normalize(string rawGroup)
    {
        var normalized = rawGroup.Trim().ToUpperInvariant();
        var hyphenIndex = normalized.IndexOf('-');
        if (hyphenIndex <= 0)
            return JoinWordsWithHyphen(normalized);

        var prefix = JoinWordsWithHyphen(normalized[..hyphenIndex]);
        var suffix = normalized[hyphenIndex..];
        return prefix + suffix;
    }

    private static string JoinWordsWithHyphen(string text) =>
        string.Join('-', text.Split(' ', StringSplitOptions.RemoveEmptyEntries));
}