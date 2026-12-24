using Baksis.Application.TipCodes;
using Baksis.Domain.TipCodes;

namespace Baksis.UnitTests.TipCodes;

public class TipCodeGeneratorTests
{
    [Fact]
    public void Generated_codes_are_valid_and_differ()
    {
        var generator = new TipCodeGenerator();

        var codes = Enumerable.Range(0, 1000).Select(_ => generator.Generate()).ToList();

        Assert.All(codes, code =>
        {
            Assert.Equal(TipCode.CodeLength, code.Length);
            Assert.All(code, character => Assert.Contains(character, TipCodeGenerator.Alphabet));
        });
        Assert.Equal(codes.Count, codes.Distinct().Count());
    }
}
