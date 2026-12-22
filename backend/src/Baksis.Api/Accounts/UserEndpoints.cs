using System.Security.Claims;
using Baksis.Api.Authentication;
using Baksis.Application.Accounts;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Baksis.Api.Accounts;

internal static class UserEndpoints
{
    public static void MapUserEndpoints(this IEndpointRouteBuilder routes)
    {
        var users = routes.MapGroup("/users").WithTags("Users");

        users.MapGet("/me", GetMeAsync).ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<Results<Ok<UserProfile>, UnauthorizedHttpResult>> GetMeAsync(
        ClaimsPrincipal principal,
        IUserAccounts accounts)
    {
        // A token stays valid for a few minutes after its account is deleted.
        var profile = await accounts.FindAsync(principal.GetUserId());
        return profile is null ? TypedResults.Unauthorized() : TypedResults.Ok(profile);
    }
}
