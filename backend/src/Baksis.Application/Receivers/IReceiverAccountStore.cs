using Baksis.Domain.Receivers;

namespace Baksis.Application.Receivers;

public interface IReceiverAccountStore
{
    Task<ReceiverAccount?> FindByUserAsync(Guid userId);

    Task<ReceiverAccount?> FindByStripeAccountAsync(string stripeAccountId);

    /// <summary>Does nothing when the user already has an account, because another request saved it first.</summary>
    Task AddIfMissingAsync(ReceiverAccount account);

    Task SaveChangesAsync();
}
