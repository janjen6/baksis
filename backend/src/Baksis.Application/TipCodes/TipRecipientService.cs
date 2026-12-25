using Baksis.Application.Accounts;
using Baksis.Application.Receivers;
using Baksis.Domain.TipCodes;

namespace Baksis.Application.TipCodes;

public sealed class TipRecipientService(
    ITipCodeStore tipCodes,
    IUserAccounts accounts,
    IReceiverAccountStore receivers)
{
    /// <returns>Who gets the tips for this code, or null when the code does not exist or is no longer active.</returns>
    public async Task<TipRecipient?> FindAsync(string code)
    {
        if (await tipCodes.FindActiveByCodeAsync(code) is not { OwnerType: TipCodeOwnerType.User } tipCode
            || await accounts.FindAsync(tipCode.OwnerId) is not { } user)
        {
            return null;
        }

        var receiver = await receivers.FindByUserAsync(tipCode.OwnerId);
        return new TipRecipient(user.DisplayName, receiver is { CanReceiveTips: true });
    }
}
