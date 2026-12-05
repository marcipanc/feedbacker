namespace feedbacker.Domain;

public record MetricCalculationTask(IStatisticCalculator Calculator, StatisticFilter Filter);

public class SurveyStatisticsRunner
{
    public IReadOnlyList<StatisticResult> CalculateAll(
        IEnumerable<StudentResponse> studentResponses,
        IEnumerable<MetricCalculationTask> tasks)
    {
        ArgumentNullException.ThrowIfNull(studentResponses);
        ArgumentNullException.ThrowIfNull(tasks);

        var materializedResponses = studentResponses.ToList();
        return tasks
            .Select(task => task.Calculator.Calculate(materializedResponses, task.Filter))
            .ToList();
    }
}