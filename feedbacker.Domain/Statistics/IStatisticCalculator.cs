namespace feedbacker.Domain;

public interface IStatisticCalculator
{
    string Name { get; }
    StatisticResult Calculate(IEnumerable<StudentResponse> studentResponses, StatisticFilter context);
}