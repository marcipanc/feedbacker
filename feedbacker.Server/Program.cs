using feedbacker.Application;
using feedbacker.Infrastructure;
using feedbacker.Infrastructure.Repository;
using feedbacker.Server.Middleware;
using feedbacker.Server.Reports;
using LiteDB;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSerilog((services, lc) => lc
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services));

builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = ctx =>
    {
        ctx.ProblemDetails.Extensions["timestamp"] = DateTime.UtcNow;
        ctx.ProblemDetails.Instance = $"{ctx.HttpContext.Request.Method} {ctx.HttpContext.Request.Path}";
    };
});

builder.Services.AddControllers();
builder.Services.AddScoped<IStatisticsProcessor, StatisticsProcessor>();
builder.Services.AddScoped<ISurveyReportBuilder, SurveyReportBuilder>();

builder.Services.AddSingleton<IReportIoFactory, ReportIoFactory>();

builder.Services.AddOptions<LiteDbOptions>()
    .BindConfiguration(LiteDbOptions.SectionName)
    .Validate(o => !string.IsNullOrWhiteSpace(o.DatabaseLocation), "Not set: LiteDb:DatabasePath")
    .ValidateOnStart();

builder.Services.AddSingleton<ILiteDbContext, LiteDbContext>();

builder.Services.AddSingleton<IReportRepository, ReportRepository>();

builder.Services.AddOpenApi();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

app.UseSerilogRequestLogging();

app.UseExceptionHandler();

app.UseStatusCodePages();

app.UseDefaultFiles();
app.MapStaticAssets();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.MapFallbackToFile("/index.html");

app.Run();
