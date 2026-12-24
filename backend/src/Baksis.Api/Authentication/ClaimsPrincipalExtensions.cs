using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Baksis.Api.Authentication;

internal static class ClaimsPrincipalExtensions
{
    /// <summary>Reads the user id from the access token. Use it only on endpoints that need a signed-in user.</summary>
    public static Guid GetUserId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? throw new InvalidOperationException("The access token has no user id."));
}
