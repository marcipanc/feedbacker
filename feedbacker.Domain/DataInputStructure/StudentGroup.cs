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
        var trimmed = rawGroup.Trim();
        var hyphenIndex = trimmed.IndexOf('-');
        if (hyphenIndex <= 0)
            return trimmed.Replace(' ', '-');

        var prefix = trimmed[..hyphenIndex].Replace(' ', '-');
        var suffix = trimmed[hyphenIndex..];
        return prefix + suffix;
    }
}