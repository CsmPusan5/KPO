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
Console.WriteLine(">>> STEP 1: before builder.Build");
var app = builder.Build();

Console.WriteLine(">>> STEP 2: after builder.Build");

using (var scope = app.Services.CreateScope())
{
    Console.WriteLine(">>> STEP 3: in scope");
    var db = scope.ServiceProvider.GetRequiredService<AnalysisDbContext>();
    Console.WriteLine(">>> STEP 4: db resolved");

    var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
    Console.WriteLine($">>> STEP 5: pending = [{string.Join(", ", pending)}]");

    await db.Database.MigrateAsync();
    Console.WriteLine(">>> STEP 6: migrated");
}

Console.WriteLine(">>> STEP 7: before MapControllers");
app.MapControllers();
Console.WriteLine(">>> STEP 8: before Run");
app.Run();