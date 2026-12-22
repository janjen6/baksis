namespace Baksis.Domain.Accounts;

/// <summary>Keeps a user signed in on one device. Each token works once and is then replaced by a new one.</summary>
public sealed class RefreshToken
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

    // Used by EF Core.
    private RefreshToken()
    {
    }

    private RefreshToken(Guid userId, Guid familyId, string tokenHash, DateTimeOffset createdAt)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User is required.", nameof(userId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);

        Id = Guid.CreateVersion7(createdAt);
        UserId = userId;
        FamilyId = familyId;
        TokenHash = tokenHash;
        CreatedAt = createdAt;
        ExpiresAt = createdAt + Lifetime;
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    /// <summary>Shared by all tokens that come from the same sign-in.</summary>
    public Guid FamilyId { get; private set; }

    public string TokenHash { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    public bool IsRevoked => RevokedAt is not null;

    public static RefreshToken StartFamily(Guid userId, string tokenHash, DateTimeOffset now) =>
        new(userId, Guid.CreateVersion7(now), tokenHash, now);

    public bool IsExpired(DateTimeOffset now) => now >= ExpiresAt;

    /// <summary>Revokes this token and returns the one that replaces it.</summary>
    public RefreshToken Rotate(string newTokenHash, DateTimeOffset now)
    {
        if (IsRevoked || IsExpired(now))
        {
            throw new InvalidOperationException("Only an active token can be rotated.");
        }

        RevokedAt = now;
        return new RefreshToken(UserId, FamilyId, newTokenHash, now);
    }
}
