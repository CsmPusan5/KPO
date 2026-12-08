using Gateway.Infrastructure;
using Gateway.UseCases;
using Gateway.Web.Middleware;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

var builder = WebApplication.CreateBuilder(args);

// Слои
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddUseCases();

// Web
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

builder.WebHost.ConfigureKestrel(o =>
{
    o.Limits.MaxRequestBodySize = 100L << 20;
    o.Limits.KeepAliveTimeout = TimeSpan.FromMinutes(3);
    o.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(30);
});

builder.Services.Configure<FormOptions>(opts =>
{
    opts.MultipartBodyLengthLimit = 100L << 20;
});

builder.Services.Configure<Microsoft.Extensions.Http.HttpClientFactoryOptions>(
    Microsoft.Extensions.Options.Options.DefaultName, _ => { });

var app = builder.Build();

// Pipeline
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => {
        options.SwaggerEndpoint("/openapi/v1.json", "My API v1");
    });
}

app.MapControllers();
app.MapHealthChecks("/health");
app.Run();

public partial class Program;