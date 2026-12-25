using Baksis.Domain.TipCodes;

namespace Baksis.Application.TipCodes;

public interface ITipCodeStore
{
    Task<TipCode?> FindActiveAsync(TipCodeOwnerType ownerType, Guid ownerId);

    Task<TipCode?> FindActiveByCodeAsync(string code);

    /// <returns>False when the owner already has an active code, or when another owner has the same code.</returns>
    Task<bool> TryAddAsync(TipCode tipCode);
}
