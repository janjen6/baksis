using Baksis.Application.Accounts;
using Baksis.Domain.Accounts;
using Baksis.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Baksis.Infrastructure.Accounts;

internal sealed class RefreshTokenStore(BaksisDbContext dbContext) : IRefreshTokenStore
{
    public Task<RefreshToken?> FindByHashAsync(string tokenHash) =>
        dbContext.RefreshTokens.SingleOrDefaultAsync(token => token.TokenHash == tokenHash);

    public async Task AddAsync(RefreshToken token)
    {
        dbContext.RefreshTokens.Add(token);
        await dbContext.SaveChangesAsync();
    }

    public async Task<bool> TrySaveRotationAsync(RefreshToken oldToken, RefreshToken newToken)
    {
        dbContext.RefreshTokens.Add(newToken);
        try
        {
            // One SaveChanges is one transaction. RevokedAt is a concurrency token, so only one request can win.
            await dbContext.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    public async Task RevokeFamilyAsync(Guid familyId, DateTimeOffset now)
    {
        var active = dbContext.RefreshTokens.Where(token => token.FamilyId == familyId && token.RevokedAt == null);

        // A rotation that commits during the update adds a token that the update did not see, so check again.
        do
        {
            await active.ExecuteUpdateAsync(update => update.SetProperty(token => token.RevokedAt, now));
        }
        while (await active.AnyAsync());
    }
}
