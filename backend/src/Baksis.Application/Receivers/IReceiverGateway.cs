namespace Baksis.Application.Receivers;

/// <summary>What this app needs from Stripe to let users receive tips.</summary>
/// <remarks>Every method throws <see cref="PaymentProviderException"/> when Stripe cannot do its part.</remarks>
public interface IReceiverGateway
{
    /// <summary>Opens a Stripe account for the user. Repeated calls for one user return the same account.</summary>
    /// <returns>The id of the Stripe account.</returns>
    Task<string> CreateAccountAsync(Guid userId, string email);

    /// <returns>The address of Stripe's page for identity and bank details. It works once, for a few minutes.</returns>
    Task<string> CreateOnboardingLinkAsync(string stripeAccountId, OnboardingPages pages);

    Task<bool> CanReceiveTipsAsync(string stripeAccountId);

    /// <summary>Checks that a webhook really comes from Stripe and reads which account it is about.</summary>
    /// <param name="stripeAccountId">Null when the event is not about receiving tips.</param>
    /// <returns>False when the signature is missing or wrong.</returns>
    bool TryReadEvent(string body, string? signature, out string? stripeAccountId);
}
