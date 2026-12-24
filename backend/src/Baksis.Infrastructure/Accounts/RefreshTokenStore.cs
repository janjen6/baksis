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

    public Task RevokeFamilyAsync(Guid familyId, DateTimeOffset now) =>
        RevokeAsync(dbContext.RefreshTokens.Where(token => token.FamilyId == familyId), now);

    public Task RevokeAllAsync(Guid userId, DateTimeOffset now) =>
        RevokeAsync(dbContext.RefreshTokens.Where(token => token.UserId == userId), now);

    private static async Task RevokeAsync(IQueryable<RefreshToken> tokens, DateTimeOffset now)
    {
        var active = tokens.Where(token => token.RevokedAt == null);

        // A rotation that commits during the update adds a token that the update did not see, so check again.
        do
        {
            await active.ExecuteUpdateAsync(update => update.SetProperty(token => token.RevokedAt, now));
        }
        while (await active.AnyAsync());
    }
}
