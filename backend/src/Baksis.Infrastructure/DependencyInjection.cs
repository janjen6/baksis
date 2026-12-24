using Baksis.Infrastructure.Health;
using Baksis.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Baksis.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Health checks with this tag decide if the API can receive traffic.</summary>
    public const string ReadyTag = "ready";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddDbContext<BaksisDbContext>((provider, options) =>
            options.UseNpgsql(GetConnectionString(provider, "Postgres")));

        services.AddSingleton<IConnectionMultiplexer>(provider =>
        {
            var options = ConfigurationOptions.Parse(GetConnectionString(provider, "Redis"));

            // Start even when Redis is down, and keep retrying in the background.
            options.AbortOnConnectFail = false;
            return ConnectionMultiplexer.Connect(options);
        });

        services.AddHealthChecks()
            .AddDbContextCheck<BaksisDbContext>("postgres", tags: [ReadyTag])
            .AddCheck<RedisHealthCheck>("redis", tags: [ReadyTag]);

        return services;
    }

    private static string GetConnectionString(IServiceProvider provider, string name) =>
        provider.GetRequiredService<IConfiguration>().GetConnectionString(name)
        ?? throw new InvalidOperationException($"Connection string '{name}' is missing.");
}
