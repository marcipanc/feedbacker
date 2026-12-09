namespace feedbacker.Application;

public record struct UserId(Guid Value)
{
    public static UserId New() => new (Guid.NewGuid());
    public static UserId Empty() => new (Guid.Empty); 
}

public record struct ReportId(Guid Value)
{
    public static ReportId New() => new(Guid.NewGuid());
    public static ReportId Empty() => new(Guid.Empty);
}

