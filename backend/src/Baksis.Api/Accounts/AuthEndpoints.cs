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
        auth.MapPost("/confirm-email", ConfirmEmailAsync)
            .WithValidation<ConfirmEmailRequest>()
            .AllowAnonymous();
        auth.MapPost("/resend-confirmation", ResendConfirmationAsync)
            .WithValidation<EmailRequest>()
            .AllowAnonymous();
        auth.MapPost("/forgot-password", ForgotPasswordAsync)
            .WithValidation<EmailRequest>()
            .AllowAnonymous();
        auth.MapPost("/reset-password", ResetPasswordAsync)
            .WithValidation<ResetPasswordRequest>()
            .AllowAnonymous();
        auth.MapPost("/login", LoginAsync)
            .WithValidation<LoginRequest>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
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
        AccountService accounts)
    {
        var profile = await accounts.RegisterAsync(request.Email, request.Password, request.DisplayName);

        return profile is null
            ? TypedResults.Problem("This email is already registered.", statusCode: StatusCodes.Status409Conflict)
            : TypedResults.Created("/api/v1/users/me", profile);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> ConfirmEmailAsync(
        ConfirmEmailRequest request,
        IUserAccounts accounts) =>
        await accounts.ConfirmEmailAsync(request.Email, request.Code) ? TypedResults.NoContent() : WrongCode();

    // Always the same answer, so it does not reveal which emails are registered.
    private static async Task<Accepted> ResendConfirmationAsync(EmailRequest request, AccountService accounts)
    {
        await accounts.SendConfirmationAsync(request.Email);
        return TypedResults.Accepted((string?)null);
    }

    // Always the same answer, for the same reason as above.
    private static async Task<Accepted> ForgotPasswordAsync(EmailRequest request, AccountService accounts)
    {
        await accounts.SendPasswordResetAsync(request.Email);
        return TypedResults.Accepted((string?)null);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> ResetPasswordAsync(
        ResetPasswordRequest request,
        AccountService accounts) =>
        await accounts.ResetPasswordAsync(request.Email, request.Code, request.NewPassword)
            ? TypedResults.NoContent()
            : WrongCode();

    private static async Task<Results<Ok<SessionTokens>, ProblemHttpResult>> LoginAsync(
        LoginRequest request,
        IUserAccounts accounts,
        SessionService sessions)
    {
        var check = await accounts.CheckPasswordAsync(request.Email, request.Password);
        if (check is null)
        {
            // One message for every reason, so it does not reveal which emails are registered.
            return TypedResults.Problem("Wrong email or password.", statusCode: StatusCodes.Status401Unauthorized);
        }

        // Safe to say, because the caller has just proved that they know the password.
        return check.IsEmailConfirmed
            ? TypedResults.Ok(await sessions.StartAsync(check.User))
            : TypedResults.Problem("Confirm your email first.", statusCode: StatusCodes.Status403Forbidden);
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

    private static ProblemHttpResult WrongCode() =>
        TypedResults.Problem("The code is wrong or has expired.", statusCode: StatusCodes.Status400BadRequest);
}
