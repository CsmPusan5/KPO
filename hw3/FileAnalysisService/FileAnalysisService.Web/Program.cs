using FileAnalysisService.Infrastructure;
using FileAnalysisService.Infrastructure.Persistence;
using FileAnalysisService.UseCases;
using FileAnalysisService.Web.Middleware;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Слои
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddUseCases();

// Web
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

var app = builder.Build();

// Миграции
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var db = scope.ServiceProvider.GetRequiredService<AnalysisDbContext>();

    logger.LogInformation(
        "EF: context assembly = {Assembly}",
        typeof(AnalysisDbContext).Assembly.GetName().Name);

    var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
    logger.LogInformation("EF: pending migrations = [{Pending}]", string.Join(", ", pending));

    await db.Database.MigrateAsync();

    var applied = (await db.Database.GetAppliedMigrationsAsync()).ToList();
    logger.LogInformation("EF: applied migrations = [{Applied}]", string.Join(", ", applied));
}

// Pipeline
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "My FileAnalysisService V1");
    });
}

app.MapControllers();
app.MapHealthChecks("/health");
app.Run();

public partial class Program;