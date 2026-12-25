using Baksis.Application.Accounts;
using Baksis.Application.Email;
using Baksis.Application.Receivers;
using Baksis.Application.TipCodes;
using Baksis.Infrastructure.Accounts;
using Baksis.Infrastructure.Email;
using Baksis.Infrastructure.Health;
using Baksis.Infrastructure.Persistence;
using Baksis.Infrastructure.Receivers;
using Baksis.Infrastructure.TipCodes;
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

        services.AddIdentityCore<User>(options =>
            {
                options.User.RequireUniqueEmail = true;

                // The user name is the email, so the email rules decide which characters are allowed.
                options.User.AllowedUserNameCharacters = "";

                // Length protects better than forced digits and symbols, which people solve with "Password1!".
                options.Password.RequiredLength = AccountRules.PasswordMinLength;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;

                options.Tokens.EmailConfirmationTokenProvider = EmailCodeTokenProvider.Name;
                options.Tokens.PasswordResetTokenProvider = EmailCodeTokenProvider.Name;

                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddEntityFrameworkStores<BaksisDbContext>()
            .AddTokenProvider<EmailCodeTokenProvider>(EmailCodeTokenProvider.Name);
        services.AddScoped<IUserAccounts, UserAccounts>();
        services.AddScoped<IRefreshTokenStore, RefreshTokenStore>();
        services.AddScoped<ITipCodeStore, TipCodeStore>();
        services.AddScoped<IReceiverAccountStore, ReceiverAccountStore>();

        services.AddOptions<StripeOptions>().BindConfiguration(StripeOptions.SectionName);
        services.AddSingleton<IReceiverGateway, StripeReceiverGateway>();

        services.AddOptions<EmailOptions>()
            .BindConfiguration(EmailOptions.SectionName)
            .Validate(options => options.Host != "" && options.From != "", "Email:Host and Email:From are required.")
            .ValidateOnStart();
        services.AddSingleton<IEmailSender, SmtpEmailSender>();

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
