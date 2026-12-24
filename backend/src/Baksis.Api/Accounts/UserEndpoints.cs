using System.Security.Claims;
using Baksis.Api.Authentication;
using Baksis.Api.Validation;
using Baksis.Application;
using Baksis.Application.Accounts;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Localization;

namespace Baksis.Api.Accounts;

internal static class UserEndpoints
{
    public static void MapUserEndpoints(this IEndpointRouteBuilder routes)
    {
        var users = routes.MapGroup("/users").WithTags("Users");

        users.MapGet("/me", GetMeAsync).ProducesProblem(StatusCodes.Status401Unauthorized);
        users.MapPatch("/me", ChangeMeAsync)
            .WithValidation<ChangeProfileRequest>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        // POST, because the password goes in the body and some proxies drop the body of a DELETE.
        users.MapPost("/me/delete", DeleteMeAsync)
            .WithValidation<DeleteAccountRequest>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<Results<Ok<UserProfile>, UnauthorizedHttpResult>> GetMeAsync(
        ClaimsPrincipal principal,
        IUserAccounts accounts)
    {
        // A token stays valid for a few minutes after its account is deleted.
        var profile = await accounts.FindAsync(principal.GetUserId());
        return profile is null ? TypedResults.Unauthorized() : TypedResults.Ok(profile);
    }

    private static async Task<Results<Ok<UserProfile>, UnauthorizedHttpResult>> ChangeMeAsync(
        ChangeProfileRequest request,
        ClaimsPrincipal principal,
        IUserAccounts accounts)
    {
        var profile = await accounts.ChangeDisplayNameAsync(principal.GetUserId(), request.DisplayName);
        return profile is null ? TypedResults.Unauthorized() : TypedResults.Ok(profile);
    }

    private static async Task<Results<NoContent, ValidationProblem>> DeleteMeAsync(
        DeleteAccountRequest request,
        ClaimsPrincipal principal,
        IUserAccounts accounts,
        IStringLocalizer<Texts> texts)
    {
        // Not 401. That means a bad access token, and the app would answer it with a refresh.
        return await accounts.DeleteAsync(principal.GetUserId(), request.Password)
            ? TypedResults.NoContent()
            : TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                [nameof(request.Password)] = [texts["Wrong password."]],
            });
    }
}
