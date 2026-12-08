using FileAnalysisService.Entity.Abstractions;
using FileAnalysisService.Infrastructure.Analysis;
using FileAnalysisService.Infrastructure.Http;
using FileAnalysisService.Infrastructure.Persistence;
using FileAnalysisService.Infrastructure.Persistence.Repositories;
using FileAnalysisService.UseCases.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace FileAnalysisService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration config)
    {
        // EF Core / Postgres
        services.AddDbContext<AnalysisDbContext>(opts =>
            opts.UseNpgsql(config.GetConnectionString("Postgres")));

        services.AddScoped<IBuildReportRepository, BuildReportRepository>();
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AnalysisDbContext>());

        // Разбор архива.
        services.AddSingleton<IArchiveReader, ZipArchiveReader>();

        // HTTP-клиент к Store
        services.Configure<StoreClientOptions>(config.GetSection("Store"));
        services.AddHttpClient<IArtifactFetcher, StoreHttpArtifactFetcher>((sp, http) =>
        {
            var opts = sp.GetRequiredService<IOptions<StoreClientOptions>>().Value;
            http.BaseAddress = new Uri(opts.BaseUrl);
            http.Timeout = TimeSpan.FromSeconds(opts.TimeoutSeconds);
        });

        return services;
    }
}