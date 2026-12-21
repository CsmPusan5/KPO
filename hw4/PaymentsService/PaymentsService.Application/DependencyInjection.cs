using Microsoft.Extensions.DependencyInjection;
using PaymentsService.Application.Services;

namespace PaymentsService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<CreateAccountService>();
        services.AddScoped<DepositService>();
        services.AddScoped<GetBalanceService>();
        services.AddScoped<ProcessOrderPaymentService>();
        return services;
    }
}
