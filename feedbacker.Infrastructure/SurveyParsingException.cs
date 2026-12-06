namespace feedbacker.Infrastructure;

public sealed class SurveyParsingException : Exception
{
    public string? MissingColumn { get; }

    public SurveyParsingException(string message)
        : base(message)
    {
    }

    public SurveyParsingException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public SurveyParsingException(string message, string missingColumn)
        : base(message)
    {
        MissingColumn = missingColumn;
    }
}