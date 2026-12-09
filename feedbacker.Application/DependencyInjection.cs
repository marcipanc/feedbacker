using Microsoft.Extensions.DependencyInjection;

namespace feedbacker.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IStatisticsProcessor, StatisticsProcessor>();
        services.AddScoped<ISurveyReportBuilder, SurveyReportBuilder>();
        return services; 
    }
}