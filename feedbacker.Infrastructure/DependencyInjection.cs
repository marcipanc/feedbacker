using feedbacker.Application;
using feedbacker.Infrastructure.Repository;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace feedbacker.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IHostEnvironment env)
    {
        services.AddOptions<LiteDbOptions>()
            .BindConfiguration(LiteDbOptions.SectionName)
            .PostConfigure(o => o.DatabaseLocation =
                Path.GetFullPath(o.DatabaseLocation, env.ContentRootPath))
            .ValidateOnStart();

        services.AddSingleton<ILiteDbContext, LiteDbContext>();
        services.AddSingleton<IReportRepository, ReportRepository>();
        services.AddSingleton<IUserRepository, UserRepository>();
        
        return services;
    }
}