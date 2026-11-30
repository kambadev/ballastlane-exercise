using BallastLane.Application.Abstractions;
using BallastLane.Application.Services;
using BallastLane.Infrastructure.Data;
using BallastLane.Infrastructure.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BallastLane.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddBallastLaneServices(
        this IServiceCollection services,
        IConfiguration configuration,
        JwtOptions jwtOptions)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? string.Empty;

        services.AddSingleton(jwtOptions);
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IDbConnectionFactory>(_ => new NpgsqlConnectionFactory(connectionString));
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ITokenProvider, JwtTokenProvider>();

        services.AddScoped<IUserRepository, PostgresUserRepository>();
        services.AddScoped<ITaskRepository, PostgresTaskRepository>();
        services.AddScoped<IHealthProbe, PostgresHealthProbe>();
        services.AddScoped<DatabaseInitializer>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ITaskService, TaskService>();
        services.AddScoped<IHealthService, HealthService>();

        return services;
    }

    public static JwtOptions BindJwtOptions(IConfiguration configuration)
    {
        var secret = configuration["Jwt:Secret"]
            ?? configuration["JWT_SECRET"];
        var issuer = configuration["Jwt:Issuer"];
        var audience = configuration["Jwt:Audience"];
        var expirationRaw = configuration["Jwt:ExpirationHours"];

        var defaults = new JwtOptions();
        return new JwtOptions
        {
            Secret = string.IsNullOrWhiteSpace(secret) ? defaults.Secret : secret,
            Issuer = string.IsNullOrWhiteSpace(issuer) ? defaults.Issuer : issuer,
            Audience = string.IsNullOrWhiteSpace(audience) ? defaults.Audience : audience,
            ExpirationHours = int.TryParse(expirationRaw, out var hours) && hours > 0
                ? hours
                : defaults.ExpirationHours
        };
    }
}
