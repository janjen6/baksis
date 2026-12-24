using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Baksis.Domain.Accounts;

namespace Baksis.Application.Accounts;

/// <summary>Starts, extends and ends sign-in sessions. A session is one family of refresh tokens.</summary>
public sealed class SessionService(
    IUserAccounts accounts,
    IRefreshTokenStore refreshTokens,
    IAccessTokenIssuer accessTokens,
    TimeProvider timeProvider)
{
    public async Task<SessionTokens> StartAsync(UserProfile user)
    {
        var secret = CreateSecret();
        await refreshTokens.AddAsync(RefreshToken.StartFamily(user.Id, Hash(secret), timeProvider.GetUtcNow()));
        return CreateTokens(user, secret);
    }

    /// <returns>New tokens, or null when the user has to sign in again.</returns>
    public async Task<SessionTokens?> RefreshAsync(string refreshToken)
    {
        var now = timeProvider.GetUtcNow();
        var current = await refreshTokens.FindByHashAsync(Hash(refreshToken));
        if (current is null || current.IsExpired(now))
        {
            return null;
        }

        if (!current.IsRevoked)
        {
            // Read the account again, so a changed role reaches the new access token.
            if (await accounts.FindAsync(current.UserId) is not { } user)
            {
                return null;
            }

            var secret = CreateSecret();
            if (await refreshTokens.TrySaveRotationAsync(current, current.Rotate(Hash(secret), now)))
            {
                return CreateTokens(user, secret);
            }
        }

        // The token was already used, so two parties have it and one of them may be a thief. Sign both out.
        await refreshTokens.RevokeFamilyAsync(current.FamilyId, now);
        return null;
    }

    public async Task EndAsync(Guid userId, string refreshToken)
    {
        var current = await refreshTokens.FindByHashAsync(Hash(refreshToken));
        if (current is not null && current.UserId == userId)
        {
            await refreshTokens.RevokeFamilyAsync(current.FamilyId, timeProvider.GetUtcNow());
        }
    }

    /// <summary>Signs the user out on every device.</summary>
    public Task EndAllAsync(Guid userId) => refreshTokens.RevokeAllAsync(userId, timeProvider.GetUtcNow());

    private static string CreateSecret() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    // A fast hash is enough here. Unlike a password, 32 random bytes cannot be guessed.
    private static string Hash(string secret) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));

    private SessionTokens CreateTokens(UserProfile user, string refreshToken)
    {
        var accessToken = accessTokens.Issue(user.Id, user.Role);
        return new SessionTokens(accessToken.Token, accessToken.ExpiresAt, refreshToken);
    }
}
