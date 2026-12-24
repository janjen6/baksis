using Baksis.Domain.Accounts;

namespace Baksis.UnitTests.Accounts;

public class EmailCodeTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Code_is_accepted_the_way_people_type_it()
    {
        var (plain, code) = EmailCode.Create(Now);

        Assert.True(code.Matches(plain, Now));
        Assert.True(code.Matches($" {plain[..4]}-{plain[4..]} ".ToLowerInvariant(), Now));
        Assert.False(code.Matches("AAAAAAAA", Now));
    }

    [Fact]
    public void Code_expires_after_30_minutes()
    {
        var (plain, code) = EmailCode.Create(Now);

        Assert.True(code.Matches(plain, Now.AddMinutes(29)));
        Assert.False(code.Matches(plain, Now.AddMinutes(30)));
    }

    [Fact]
    public void New_code_can_be_sent_after_a_minute()
    {
        var (_, code) = EmailCode.Create(Now);

        Assert.False(code.CanBeReplaced(Now.AddSeconds(59)));
        Assert.True(code.CanBeReplaced(Now.AddSeconds(60)));
    }
}
