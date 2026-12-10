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

    public bool MatchesFilter(string rawFilter)
    {
        if (string.IsNullOrWhiteSpace(rawFilter))
            return true;

        var normalizedFilter = Normalize(rawFilter);
        return string.Equals(Value, normalizedFilter, StringComparison.OrdinalIgnoreCase)
            || Value.StartsWith(normalizedFilter + "-", StringComparison.OrdinalIgnoreCase);
    }

    public override string ToString() => Value;

    private static string Normalize(string rawGroup)
    {
        var parts = rawGroup
            .Trim()
            .ToUpperInvariant()
            .Split([' ', '-'], StringSplitOptions.RemoveEmptyEntries);

        var compact = string.Join('-', parts);
        var firstDigitIndex = FindFirstDigitIndex(compact);
        if (firstDigitIndex > 0 && compact[firstDigitIndex - 1] != '-')
            compact = compact.Insert(firstDigitIndex, "-");

        return compact;
    }

    private static int FindFirstDigitIndex(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsDigit(text[i]))
                return i;
        }

        return -1;
    }
}