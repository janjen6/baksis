using System.Security.Cryptography;
using Baksis.Domain.TipCodes;

namespace Baksis.Application.TipCodes;

/// <summary>Creates codes that cannot be guessed, so it uses a cryptographic generator instead of Random.</summary>
public sealed class TipCodeGenerator : ITipCodeGenerator
{
    // Leaves out 0, O, I and l, which are easy to confuse when read from a printed code.
    public const string Alphabet = "123456789ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz";

    public string Generate() => RandomNumberGenerator.GetString(Alphabet, TipCode.CodeLength);
}
