using Baksis.Domain.Accounts;

namespace Baksis.UnitTests.Accounts;

public class RefreshTokenTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Rotation_revokes_the_token_and_continues_the_family()
    {
        var first = RefreshToken.StartFamily(Guid.NewGuid(), "first", Now);

        var second = first.Rotate("second", Now.AddDays(1));

        Assert.True(first.IsRevoked);
        Assert.False(second.IsRevoked);
        Assert.Equal(first.FamilyId, second.FamilyId);
        Assert.Equal(first.UserId, second.UserId);
        Assert.Equal(Now.AddDays(31), second.ExpiresAt);
    }

    [Fact]
    public void Used_token_cannot_be_rotated_again()
    {
        var token = RefreshToken.StartFamily(Guid.NewGuid(), "first", Now);
        token.Rotate("second", Now);

        Assert.Throws<InvalidOperationException>(() => token.Rotate("third", Now));
    }

    [Fact]
    public void Token_expires_after_30_days()
    {
        var token = RefreshToken.StartFamily(Guid.NewGuid(), "first", Now);

        Assert.False(token.IsExpired(Now.AddDays(30).AddTicks(-1)));
        Assert.True(token.IsExpired(Now.AddDays(30)));
    }

    [Fact]
    public void User_is_required() =>
        Assert.Throws<ArgumentException>(() => RefreshToken.StartFamily(Guid.Empty, "first", Now));
}
