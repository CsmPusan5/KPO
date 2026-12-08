using Gateway.UseCases.Assignments;
using Gateway.UseCases.Reports;
using Gateway.UseCases.Submissions;
using Microsoft.Extensions.DependencyInjection;

namespace Gateway.UseCases;

public static class DependencyInjection
{
    public static IServiceCollection AddUseCases(this IServiceCollection services)
    {
        // Submissions
        services.AddScoped<SubmitWorkUseCase>();
        services.AddScoped<GetSubmissionDetailsUseCase>();
        services.AddScoped<DownloadArtifactUseCase>();

        // Assignments
        services.AddScoped<CreateAssignmentUseCase>();
        services.AddScoped<GetAssignmentSummaryUseCase>();

        // Reports
        services.AddScoped<GetReportUseCase>();

        return services;
    }
}