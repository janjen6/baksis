using Baksis.Application.Accounts;
using Baksis.Domain.TipCodes;

namespace Baksis.Application.TipCodes;

/// <summary>Gives every account one permanent code for its personal QR.</summary>
public sealed class TipCodeService(
    IUserAccounts accounts,
    ITipCodeStore tipCodes,
    ITipCodeGenerator generator,
    TimeProvider timeProvider)
{
    private const int MaxAttempts = 3;

    /// <summary>Creates the code on the first call and returns the same one from then on.</summary>
    /// <returns>The code, or null when the account no longer exists.</returns>
    public async Task<string?> GetOrCreateForUserAsync(Guid userId)
    {
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            if (await tipCodes.FindActiveAsync(TipCodeOwnerType.User, userId) is { } existing)
            {
                return existing.Code;
            }

            if (await accounts.FindAsync(userId) is null)
            {
                return null;
            }

            var created = new TipCode(generator.Generate(), TipCodeOwnerType.User, userId, timeProvider.GetUtcNow());
            if (await tipCodes.TryAddAsync(created))
            {
                return created.Code;
            }

            // Another request was faster, so the next round finds its code. Or the code is taken, so make a new one.
        }

        throw new InvalidOperationException($"No tip code could be saved in {MaxAttempts} attempts.");
    }
}
