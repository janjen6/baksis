using Baksis.Application.Accounts;
using Baksis.Application.Receivers;
using Baksis.Application.TipCodes;
using Microsoft.Extensions.DependencyInjection;

namespace Baksis.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services
            .AddSingleton(TimeProvider.System)
            .AddSingleton<ITipCodeGenerator, TipCodeGenerator>()
            .AddScoped<TipCodeService>()
            .AddScoped<TipRecipientService>()
            .AddScoped<ReceiverService>()
            .AddScoped<AccountService>()
            .AddScoped<SessionService>();
}
