using FileAnalysisService.UseCases.Analysis;
using FileAnalysisService.UseCases.Reports;
using Microsoft.Extensions.DependencyInjection;

namespace FileAnalysisService.UseCases;

public static class DependencyInjection
{
    public static IServiceCollection AddUseCases(this IServiceCollection services)
    {
        services.AddScoped<AnalyzeSubmissionUseCase>();
        services.AddScoped<GetReportUseCase>();
        services.AddScoped<GetReportsByAssignmentUseCase>();
        services.AddSingleton<IFileAnalyzer, Analyzer>();
        return services;
    }
}