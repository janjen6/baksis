using Baksis.Domain.Accounts;

namespace Baksis.Application.Accounts;

public interface IRefreshTokenStore
{
    Task<RefreshToken?> FindByHashAsync(string tokenHash);

    Task AddAsync(RefreshToken token);

    /// <summary>Saves a rotation: the old token is revoked and the new one is added, both or neither.</summary>
    /// <returns>False when another request used the old token first.</returns>
    Task<bool> TrySaveRotationAsync(RefreshToken oldToken, RefreshToken newToken);

    /// <summary>Revokes every token that comes from the same sign-in.</summary>
    Task RevokeFamilyAsync(Guid familyId, DateTimeOffset now);

    /// <summary>Revokes every token of the user, on all devices.</summary>
    Task RevokeAllAsync(Guid userId, DateTimeOffset now);
}
