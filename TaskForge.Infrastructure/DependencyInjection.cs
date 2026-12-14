using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Infrastructure.Persistence;
using TaskForge.Infrastructure.Persistence.Outbox;
using TaskForge.Infrastructure.Services;

namespace TaskForge.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<TaskForgeDbContext>(options =>
            options.UseSqlite(configuration.GetConnectionString("DefaultConnection") ?? "Data Source=taskforge.db"));

        // The application layer only ever sees the interface.
        services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<TaskForgeDbContext>());

        services.AddHttpContextAccessor();

        services.AddSingleton<IDateTime, DateTimeService>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();

        services.Configure<JwtSettings>(configuration.GetSection(nameof(JwtSettings)));
        services.AddSingleton<ITokenService, JwtTokenService>();

        services.AddHostedService<OutboxDispatcher>();

        return services;
    }
}
