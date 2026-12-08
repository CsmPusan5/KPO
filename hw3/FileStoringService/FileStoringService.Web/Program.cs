using FileStoringService.Entity.ValueObjects;
using FileStoringService.Infrastructure;
using FileStoringService.Infrastructure.Persistence;
using FileStoringService.UseCases;
using FileStoringService.Web.Middleware;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Слои приложения
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddUseCases();

// Web
builder.Services.AddControllers();

builder.Services.AddOpenApi();

builder.Services.Configure<FormOptions>(opts =>
{
    opts.MultipartBodyLengthLimit = FileSize.MaxBytes + (1L << 20);
});

builder.Services.AddHealthChecks();

var app = builder.Build();

// Миграции
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var db = scope.ServiceProvider.GetRequiredService<FileStoringDbContext>();

    logger.LogInformation(
        "EF: context assembly = {Assembly}",
        typeof(FileStoringDbContext).Assembly.GetName().Name);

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
    // Документ доступен на /openapi/v1.json
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "File Storing Service v1");
    });

}

app.MapControllers();
app.MapHealthChecks("/health");
app.Run();

public partial class Program;