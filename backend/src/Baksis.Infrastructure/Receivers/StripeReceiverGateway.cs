using Baksis.Application.Receivers;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Events;
using Stripe.V2.Core;

// Stripe's older API has classes with the same names.
using AccountCreateOptions = Stripe.V2.Core.AccountCreateOptions;
using AccountGetOptions = Stripe.V2.Core.AccountGetOptions;
using AccountLinkCreateOptions = Stripe.V2.Core.AccountLinkCreateOptions;

namespace Baksis.Infrastructure.Receivers;

internal sealed class StripeReceiverGateway(IOptions<StripeOptions> options) : IReceiverGateway
{
    private const string MerchantConfiguration = "configuration.merchant";

    private readonly Lazy<StripeClient> _client = new(() => options.Value.SecretKey is { Length: > 0 } key
        ? new StripeClient(key, apiBase: options.Value.ApiBase)
        : throw new PaymentProviderException("Stripe:SecretKey is not set."));

    public async Task<string> CreateAccountAsync(Guid userId, string email)
    {
        var account = await CallAsync(client => client.V2.Core.Accounts.CreateAsync(
            new AccountCreateOptions
            {
                ContactEmail = email,

                // Tips go straight to the user's own Stripe account, and Stripe takes its fees and risk there.
                // Stripe does not allow a later change of these three.
                Dashboard = "full",
                Defaults = new AccountCreateDefaultsOptions
                {
                    Currency = "eur",
                    Responsibilities = new AccountCreateDefaultsResponsibilitiesOptions
                    {
                        FeesCollector = "stripe",
                        LossesCollector = "stripe",
                    },
                    Profile = new AccountCreateDefaultsProfileOptions
                    {
                        ProductDescription = "Receives tips from guests through the Bakšiš app.",
                    },
                },
                Identity = new AccountCreateIdentityOptions { Country = "at", EntityType = "individual" },
                Configuration = new AccountCreateConfigurationOptions
                {
                    Merchant = new AccountCreateConfigurationMerchantOptions
                    {
                        Capabilities = new AccountCreateConfigurationMerchantCapabilitiesOptions
                        {
                            CardPayments = new AccountCreateConfigurationMerchantCapabilitiesCardPaymentsOptions
                            {
                                Requested = true,
                            },
                        },
                    },
                },
                Metadata = new Dictionary<string, string> { ["userId"] = userId.ToString() },
            },
            // If two requests arrive at once, or our save fails, Stripe returns the first account again.
            new RequestOptions { IdempotencyKey = $"receiver-account-{userId}" }));
        return account.Id;
    }

    public async Task<string> CreateOnboardingLinkAsync(string stripeAccountId, OnboardingPages pages)
    {
        var link = await CallAsync(client => client.V2.Core.AccountLinks.CreateAsync(new AccountLinkCreateOptions
        {
            Account = stripeAccountId,
            UseCase = new AccountLinkCreateUseCaseOptions
            {
                Type = "account_onboarding",
                AccountOnboarding = new AccountLinkCreateUseCaseAccountOnboardingOptions
                {
                    ReturnUrl = pages.Finished,
                    RefreshUrl = pages.Expired,

                    // Ask for everything at once, so that payouts do not stop later because something is missing.
                    CollectionOptions = new AccountLinkCreateUseCaseAccountOnboardingCollectionOptionsOptions
                    {
                        Fields = "eventually_due",
                    },
                },
            },
        }));
        return link.Url;
    }

    public async Task<bool> CanReceiveTipsAsync(string stripeAccountId)
    {
        // Stripe leaves the merchant part empty unless the request asks for it.
        var account = await CallAsync(client => client.V2.Core.Accounts.GetAsync(
            stripeAccountId, new AccountGetOptions { Include = [MerchantConfiguration] }));
        return account.Configuration?.Merchant?.Capabilities?.CardPayments?.Status == "active";
    }

    public bool TryReadEvent(string body, string? signature, out string? stripeAccountId)
    {
        stripeAccountId = null;

        // With an empty secret anybody could sign an event.
        if (options.Value.WebhookSecret is not { Length: > 0 } secret)
        {
            throw new PaymentProviderException("Stripe:WebhookSecret is not set.");
        }

        if (string.IsNullOrEmpty(signature))
        {
            return false;
        }

        try
        {
            var notification = _client.Value.ParseEventNotification(body, signature, secret);
            stripeAccountId =
                (notification as V2CoreAccountIncludingConfigurationMerchantCapabilityStatusUpdatedEventNotification)
                ?.RelatedObject.Id;
            return true;
        }
        catch (StripeException)
        {
            return false;
        }
    }

    private async Task<T> CallAsync<T>(Func<StripeClient, Task<T>> call)
    {
        try
        {
            return await call(_client.Value);
        }
        catch (Exception exception) when (exception is StripeException or HttpRequestException or TaskCanceledException)
        {
            throw new PaymentProviderException("The call to Stripe failed.", exception);
        }
    }
}
