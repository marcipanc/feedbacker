using feedbacker.Server.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = ctx =>
    {
        ctx.ProblemDetails.Extensions["timestamp"] = DateTime.UtcNow;
        ctx.ProblemDetails.Instance = $"{ctx.HttpContext.Request.Method} {ctx.HttpContext.Request.Path}";
    };
});

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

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

app.MapGet("/test-error/{type}", (string type) =>
{
    throw type switch
    {
        "400" => new ArgumentException("Некорректный аргумент"),
        "404" => new KeyNotFoundException("Запись не найдена"),
        "409" => new InvalidOperationException("Конфликт состояния"),
        _ => new Exception("Секретная ошибка базы данных!")
    };
});

app.MapFallbackToFile("/index.html");

app.Run();
