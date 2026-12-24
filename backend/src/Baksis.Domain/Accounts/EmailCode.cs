using System.Security.Cryptography;
using System.Text;

namespace Baksis.Domain.Accounts;

/// <summary>A one-time code that proves the user can read the email address. Only its hash is kept.</summary>
public sealed record EmailCode(string Hash, DateTimeOffset SentAt)
{
    public const int Length = 8;

    // Leaves out 0, O, 1 and I, because people type this code by hand.
    public const string Alphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";

    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    // Stops anyone from filling another person's inbox.
    public static readonly TimeSpan ResendDelay = TimeSpan.FromMinutes(1);

    public static (string Plain, EmailCode Code) Create(DateTimeOffset now)
    {
        var plain = RandomNumberGenerator.GetString(Alphabet, Length);
        return (plain, new EmailCode(ComputeHash(plain), now));
    }

    public bool CanBeReplaced(DateTimeOffset now) => now >= SentAt + ResendDelay;

    /// <summary>Accepts small letters, spaces and dashes, so the user can type the code in any of these ways.</summary>
    public bool Matches(string typed, DateTimeOffset now)
    {
        var plain = typed.Replace("-", "").Replace(" ", "").ToUpperInvariant();
        return now < SentAt + Lifetime && ComputeHash(plain) == Hash;
    }

    private static string ComputeHash(string plain) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(plain)));
}
