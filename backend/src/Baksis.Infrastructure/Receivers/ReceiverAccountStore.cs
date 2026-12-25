using Baksis.Application.Receivers;
using Baksis.Domain.Receivers;
using Baksis.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Baksis.Infrastructure.Receivers;

internal sealed class ReceiverAccountStore(BaksisDbContext dbContext) : IReceiverAccountStore
{
    public Task<ReceiverAccount?> FindByUserAsync(Guid userId) =>
        dbContext.ReceiverAccounts.SingleOrDefaultAsync(receiver => receiver.UserId == userId);

    public Task<ReceiverAccount?> FindByStripeAccountAsync(string stripeAccountId) =>
        dbContext.ReceiverAccounts.SingleOrDefaultAsync(receiver => receiver.StripeAccountId == stripeAccountId);

    public async Task AddIfMissingAsync(ReceiverAccount account)
    {
        var entry = dbContext.ReceiverAccounts.Add(account);
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            entry.State = EntityState.Detached;
        }
    }

    public Task SaveChangesAsync() => dbContext.SaveChangesAsync();
}
