using FileStoringService.Entity.Abstractions;
using FileStoringService.Infrastructure.Persistence;
using FileStoringService.Infrastructure.Persistence.Repositories;
using FileStoringService.Infrastructure.Storage;
using FileStoringService.UseCases.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FileStoringService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration config)
    {
        // --- EF Core / Postgres ---
        services.AddDbContext<FileStoringDbContext>(opts =>
            opts.UseNpgsql(config.GetConnectionString("Postgres")));

        // --- Repositories ---
        services.AddScoped<IArtifactRepository, ArtifactRepository>();
        services.AddScoped<ISubmissionRepository, SubmissionRepository>();
        services.AddScoped<IAssignmentRepository, AssignmentRepository>();

        // --- UnitOfWork ---
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<FileStoringDbContext>());

        // --- File storage ---
        services.Configure<LocalFileStorageOptions>(config.GetSection("Storage"));
        services.AddSingleton<IFileStorage, LocalFileStorage>();

        return services;
    }
}