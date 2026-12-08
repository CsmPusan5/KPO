using Gateway.Entity.Abstractions;
using Gateway.Infrastructure.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Gateway.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration config)
    {
        // HTTP-клиент к Store
        services.Configure<StoreClientOptions>(config.GetSection("Store"));
        services.AddHttpClient<IStoreClient, StoreHttpClient>((sp, http) =>
        {
            var opts = sp.GetRequiredService<IOptions<StoreClientOptions>>().Value;
            http.BaseAddress = new Uri(opts.BaseUrl);
            http.Timeout = TimeSpan.FromSeconds(opts.TimeoutSeconds);
        });

        // HTTP-клиент к Analysis
        services.Configure<AnalysisClientOptions>(config.GetSection("Analysis"));
        services.AddHttpClient<IAnalysisClient, AnalysisHttpClient>((sp, http) =>
        {
            var opts = sp.GetRequiredService<IOptions<AnalysisClientOptions>>().Value;
            http.BaseAddress = new Uri(opts.BaseUrl);
            http.Timeout = TimeSpan.FromSeconds(opts.TimeoutSeconds);
        });

        return services;
    }
}