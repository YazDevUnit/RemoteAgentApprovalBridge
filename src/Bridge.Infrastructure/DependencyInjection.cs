using Bridge.Application.Interfaces;
using Bridge.Application.Services;
using Bridge.Infrastructure.BackgroundServices;
using Bridge.Infrastructure.Data;
using Bridge.Infrastructure.Repositories;
using Bridge.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Bridge.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        // Database
        services.AddDbContext<BridgeDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                b => b.MigrationsAssembly(typeof(BridgeDbContext).Assembly.FullName)));

        // Repositories
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IAgentClientRepository, AgentClientRepository>();
        services.AddScoped<IApprovalRequestRepository, ApprovalRequestRepository>();
        services.AddScoped<IMobileDeviceRepository, MobileDeviceRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();

        // Services
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<IApiKeyService, ApiKeyService>();
        services.Configure<JwtSettings>(configuration.GetSection("Jwt"));
        services.AddSingleton<IJwtService, JwtService>();
        services.AddSingleton<IPushNotificationService, LocalPushNotificationService>();

        // Application services
        services.AddScoped<ApprovalRequestService>();
        services.AddScoped<AuthService>();
        services.AddScoped<AgentClientService>();
        services.AddScoped<DeviceService>();

        // Background services
        services.AddHostedService<RequestExpirationService>();

        return services;
    }
}
