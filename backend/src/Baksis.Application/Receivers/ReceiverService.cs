using Baksis.Application.Accounts;
using Baksis.Domain.Receivers;

namespace Baksis.Application.Receivers;

/// <summary>Lets a user turn on receiving tips. Stripe collects the identity and bank details, never this app.</summary>
public sealed class ReceiverService(
    IUserAccounts accounts,
    IReceiverAccountStore receivers,
    IReceiverGateway gateway,
    TimeProvider timeProvider)
{
    /// <returns>The address of Stripe's form, or null when the account no longer exists.</returns>
    public async Task<string?> StartOnboardingAsync(Guid userId, OnboardingPages pages)
    {
        var stripeAccountId = (await receivers.FindByUserAsync(userId))?.StripeAccountId;
        if (stripeAccountId is null)
        {
            if (await accounts.FindAsync(userId) is not { } user)
            {
                return null;
            }

            stripeAccountId = await gateway.CreateAccountAsync(userId, user.Email);
            await receivers.AddIfMissingAsync(
                new ReceiverAccount(userId, stripeAccountId, timeProvider.GetUtcNow()));
        }

        return await gateway.CreateOnboardingLinkAsync(stripeAccountId, pages);
    }

    public async Task<ReceiverStatus> GetStatusAsync(Guid userId)
    {
        if (await receivers.FindByUserAsync(userId) is not { } receiver)
        {
            return ReceiverStatus.NotStarted;
        }

        // The user often comes back from Stripe before its webhook arrives, so ask instead of showing old news.
        if (!receiver.CanReceiveTips)
        {
            await UpdateAsync(receiver);
        }

        return receiver.CanReceiveTips ? ReceiverStatus.Active : ReceiverStatus.Pending;
    }

    /// <summary>Handles a webhook. The event says only that something changed, so ask Stripe for the current state.</summary>
    /// <remarks>That also makes repeated events and events in the wrong order harmless.</remarks>
    public async Task RefreshAsync(string stripeAccountId)
    {
        if (await receivers.FindByStripeAccountAsync(stripeAccountId) is { } receiver)
        {
            await UpdateAsync(receiver);
        }
    }

    private async Task UpdateAsync(ReceiverAccount receiver)
    {
        receiver.Update(await gateway.CanReceiveTipsAsync(receiver.StripeAccountId));
        await receivers.SaveChangesAsync();
    }
}
