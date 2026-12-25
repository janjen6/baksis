using Baksis.Application.TipCodes;
using Baksis.Domain.TipCodes;
using Baksis.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Baksis.Infrastructure.TipCodes;

internal sealed class TipCodeStore(BaksisDbContext dbContext) : ITipCodeStore
{
    public Task<TipCode?> FindActiveAsync(TipCodeOwnerType ownerType, Guid ownerId) =>
        dbContext.TipCodes.SingleOrDefaultAsync(tipCode =>
            tipCode.OwnerType == ownerType && tipCode.OwnerId == ownerId && tipCode.IsActive);

    public async Task<bool> TryAddAsync(TipCode tipCode)
    {
        var entry = dbContext.TipCodes.Add(tipCode);
        try
        {
            await dbContext.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Forget the rejected code. Otherwise the next save would send it again.
            entry.State = EntityState.Detached;
            return false;
        }
    }
}
