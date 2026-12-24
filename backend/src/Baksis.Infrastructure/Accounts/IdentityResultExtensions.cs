using Microsoft.AspNetCore.Identity;

namespace Baksis.Infrastructure.Accounts;

internal static class IdentityResultExtensions
{
    /// <summary>Input is validated before it reaches Identity, so an error here is a bug.</summary>
    public static void EnsureSucceeded(this IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Identity failed: {string.Join(", ", result.Errors.Select(error => error.Code))}.");
        }
    }
}
