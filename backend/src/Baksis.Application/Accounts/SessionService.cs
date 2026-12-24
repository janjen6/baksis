using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Baksis.Domain.Accounts;

namespace Baksis.Application.Accounts;

/// <summary>Starts, extends and ends sign-in sessions. A session is one family of refresh tokens.</summary>
public sealed class SessionService(
    IRefreshTokenStore refreshTokens,
    IAccessTokenIssuer accessTokens,
    TimeProvider timeProvider)
{
    public async Task<SessionTokens> StartAsync(Guid userId)
    {
        var secret = CreateSecret();
        await refreshTokens.AddAsync(RefreshToken.StartFamily(userId, Hash(secret), timeProvider.GetUtcNow()));
        return CreateTokens(userId, secret);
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
            var secret = CreateSecret();
            if (await refreshTokens.TrySaveRotationAsync(current, current.Rotate(Hash(secret), now)))
            {
                return CreateTokens(current.UserId, secret);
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

    private static string CreateSecret() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    // A fast hash is enough here. Unlike a password, 32 random bytes cannot be guessed.
    private static string Hash(string secret) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));

    private SessionTokens CreateTokens(Guid userId, string refreshToken)
    {
        var accessToken = accessTokens.Issue(userId);
        return new SessionTokens(accessToken.Token, accessToken.ExpiresAt, refreshToken);
    }
}
