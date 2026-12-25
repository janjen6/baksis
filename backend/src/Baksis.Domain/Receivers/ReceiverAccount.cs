namespace Baksis.Domain.Receivers;

/// <summary>Connects a user to the Stripe account that receives their tips. It exists only after the user starts.</summary>
public sealed class ReceiverAccount
{
    // Used by EF Core.
    private ReceiverAccount()
    {
    }

    public ReceiverAccount(Guid userId, string stripeAccountId, DateTimeOffset createdAt)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User is required.", nameof(userId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(stripeAccountId);

        UserId = userId;
        StripeAccountId = stripeAccountId;
        CreatedAt = createdAt;
    }

    public Guid UserId { get; private set; }

    public string StripeAccountId { get; private set; } = null!;

    /// <summary>What Stripe said last. Stripe can turn it off again, for example when a document expires.</summary>
    public bool CanReceiveTips { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public void Update(bool canReceiveTips) => CanReceiveTips = canReceiveTips;
}
