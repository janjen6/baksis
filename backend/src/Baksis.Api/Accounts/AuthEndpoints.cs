using System.Security.Claims;
using Baksis.Api.Authentication;
using Baksis.Api.Validation;
using Baksis.Application.Accounts;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Baksis.Api.Accounts;

internal static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder routes)
    {
        var auth = routes.MapGroup("/auth").WithTags("Auth");

        auth.MapPost("/register", RegisterAsync)
            .WithValidation<RegisterRequest>()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .AllowAnonymous();
        auth.MapPost("/login", LoginAsync)
            .WithValidation<LoginRequest>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .AllowAnonymous();
        auth.MapPost("/refresh", RefreshAsync)
            .WithValidation<RefreshTokenRequest>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .AllowAnonymous();
        auth.MapPost("/logout", LogoutAsync)
            .WithValidation<RefreshTokenRequest>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<Results<Created<UserProfile>, ProblemHttpResult>> RegisterAsync(
        RegisterRequest request,
        IUserAccounts accounts)
    {
        var profile = await accounts.CreateAsync(request.Email, request.Password, request.DisplayName);

        return profile is null
            ? TypedResults.Problem("This email is already registered.", statusCode: StatusCodes.Status409Conflict)
            : TypedResults.Created("/api/v1/users/me", profile);
    }

    private static async Task<Results<Ok<SessionTokens>, ProblemHttpResult>> LoginAsync(
        LoginRequest request,
        IUserAccounts accounts,
        SessionService sessions)
    {
        var profile = await accounts.CheckPasswordAsync(request.Email, request.Password);

        // One message for every reason, so it does not reveal which emails are registered.
        return profile is null
            ? TypedResults.Problem("Wrong email or password.", statusCode: StatusCodes.Status401Unauthorized)
            : TypedResults.Ok(await sessions.StartAsync(profile.Id));
    }

    private static async Task<Results<Ok<SessionTokens>, ProblemHttpResult>> RefreshAsync(
        RefreshTokenRequest request,
        SessionService sessions)
    {
        var tokens = await sessions.RefreshAsync(request.RefreshToken);

        return tokens is null
            ? TypedResults.Problem("Sign in again.", statusCode: StatusCodes.Status401Unauthorized)
            : TypedResults.Ok(tokens);
    }

    private static async Task<NoContent> LogoutAsync(
        RefreshTokenRequest request,
        ClaimsPrincipal principal,
        SessionService sessions)
    {
        await sessions.EndAsync(principal.GetUserId(), request.RefreshToken);
        return TypedResults.NoContent();
    }
}
