using FileStoringService.UseCases.Artifacts;
using FileStoringService.UseCases.Assignments;
using FileStoringService.UseCases.Submissions;
using Microsoft.Extensions.DependencyInjection;

namespace FileStoringService.UseCases;

public static class DependencyInjection
{
    public static IServiceCollection AddUseCases(this IServiceCollection services)
    {
        // Submissions
        services.AddScoped<CreateSubmissionUseCase>();
        services.AddScoped<GetSubmissionUseCase>();
        services.AddScoped<GetSubmissionsByAssignmentUseCase>();

        // Artifacts
        services.AddScoped<GetArtifactUseCase>();

        // Assignments
        services.AddScoped<CreateAssignmentUseCase>();
        services.AddScoped<ListAssignmentsUseCase>();

        return services;
    }
}