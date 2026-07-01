using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using QrScanner.Application.Interfaces;
using QrScanner.Application.Services;

namespace QrScanner.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IHashService, HashService>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IQrService, QrService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IHistoryService, HistoryService>();
        services.AddScoped<IUserService, UserService>();

        services.AddValidatorsFromAssemblyContaining<Validators.LoginRequestValidator>();

        return services;
    }
}
