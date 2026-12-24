using Baksis.Domain.TipCodes;

namespace Baksis.UnitTests.TipCodes;

public class TipCodeTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void New_code_is_active()
    {
        var tipCode = new TipCode("k7Qm2xPa", TipCodeOwnerType.User, Guid.NewGuid(), Now);

        Assert.True(tipCode.IsActive);
        Assert.NotEqual(Guid.Empty, tipCode.Id);
    }

    [Fact]
    public void Deactivated_code_is_not_active()
    {
        var tipCode = new TipCode("k7Qm2xPa", TipCodeOwnerType.User, Guid.NewGuid(), Now);

        tipCode.Deactivate();

        Assert.False(tipCode.IsActive);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("short")]
    [InlineData("toolong99")]
    [InlineData("k7Qm/xPa")]
    [InlineData("k7Qmšx1a")]
    public void Invalid_code_is_rejected(string? code) =>
        Assert.Throws<ArgumentException>(() => new TipCode(code!, TipCodeOwnerType.User, Guid.NewGuid(), Now));

    [Fact]
    public void Owner_is_required() =>
        Assert.Throws<ArgumentException>(() => new TipCode("k7Qm2xPa", TipCodeOwnerType.User, Guid.Empty, Now));

    [Fact]
    public void Unknown_owner_type_is_rejected() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new TipCode("k7Qm2xPa", default, Guid.NewGuid(), Now));
}
