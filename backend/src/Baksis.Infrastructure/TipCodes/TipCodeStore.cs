using Baksis.Application.TipCodes;
using Baksis.Domain.TipCodes;
using Baksis.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Baksis.Infrastructure.TipCodes;

internal sealed class TipCodeStore(BaksisDbContext dbContext) : ITipCodeStore
{
    public Task<TipCode?> FindActiveAsync(TipCodeOwnerType ownerType, Guid ownerId) =>
        dbContext.TipCodes.SingleOrDefaultAsync(tipCode =>
            tipCode.OwnerType == ownerType && tipCode.OwnerId == ownerId && tipCode.IsActive);

    public Task<TipCode?> FindActiveByCodeAsync(string code) =>
        dbContext.TipCodes.SingleOrDefaultAsync(tipCode => tipCode.Code == code && tipCode.IsActive);

    public async Task<bool> TryAddAsync(TipCode tipCode)
    {
        var entry = dbContext.TipCodes.Add(tipCode);
        try
        {
            await dbContext.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            // Forget the rejected code. Otherwise the next save would send it again.
            entry.State = EntityState.Detached;
            return false;
        }
    }
}
