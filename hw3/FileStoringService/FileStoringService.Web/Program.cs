using FileStoringService.Entity.ValueObjects;         // FileSize
using FileStoringService.Infrastructure;               // AddInfrastructure
using FileStoringService.Infrastructure.Persistence;   // FileStoringDbContext
using FileStoringService.UseCases;                     // AddUseCases
using FileStoringService.Web.Middleware;               // ExceptionHandlingMiddleware
using Microsoft.AspNetCore.Builder;                    // WebApplication
using Microsoft.AspNetCore.Http;                       // StatusCodes
using Microsoft.AspNetCore.Http.Features;              // FormOptions
using Microsoft.EntityFrameworkCore;                   // MigrateAsync
using Microsoft.Extensions.DependencyInjection;        // IServiceCollection, AddControllers
using Microsoft.Extensions.Hosting;                    // CreateBuilder, Env
using Microsoft.Extensions.Logging;                    // ILogger

var builder = WebApplication.CreateBuilder(args);

// ─────────────────────────────────────────────────────────────
// Слои приложения
// ─────────────────────────────────────────────────────────────
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddUseCases();

// ─────────────────────────────────────────────────────────────
// Web
// ─────────────────────────────────────────────────────────────
builder.Services.AddControllers();

// Встроенный OpenAPI .NET 10. Swashbuckle больше не нужен.
// Документ будет отдаваться по /openapi/v1.json.
builder.Services.AddOpenApi();

// Лимит на multipart-парсинг: должен быть >= бизнес-лимита + запас на заголовки.
// Иначе ASP.NET Core отсечёт запрос раньше, чем наш middleware вернёт 413 ProblemDetails.
builder.Services.Configure<FormOptions>(opts =>
{
    opts.MultipartBodyLengthLimit = FileSize.MaxBytes + (1L << 20);
});

builder.Services.AddHealthChecks();

var app = builder.Build();

// ─────────────────────────────────────────────────────────────
// Миграции EF Core — ДОЛЖНЫ быть:
//   1. ПОСЛЕ builder.Build()   (нужен готовый DI-контейнер)
//   2. ДО  app.Run()            (иначе недостижимы)
//   3. ДО  app.MapControllers() (иначе первый запрос может прийти до готовности схемы)
// ─────────────────────────────────────────────────────────────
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

// ─────────────────────────────────────────────────────────────
// Pipeline
// ─────────────────────────────────────────────────────────────
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    // Документ доступен на /openapi/v1.json
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "File Storing Service v1");
    });

    // Если нужен UI — добавьте пакет Scalar.AspNetCore и раскомментируйте:
    // app.MapScalarApiReference();  // UI на /scalar/v1
}

app.MapControllers();
app.MapHealthChecks("/health");
app.Run();

// Нужно для интеграционных тестов (WebApplicationFactory<Program>)
public partial class Program;