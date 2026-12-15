using feedbacker.Domain;

namespace feedbacker.Application;

internal static class MetricRules
{
    public static bool IsGlobalMetric(StatisticResult r) =>
        r.StatisticName == "NPS" ||
        r.StatisticName.StartsWith("Лучший курс:", StringComparison.OrdinalIgnoreCase);
}