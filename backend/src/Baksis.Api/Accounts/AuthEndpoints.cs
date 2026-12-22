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
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Created<UserProfile>, ProblemHttpResult>> RegisterAsync(
        RegisterRequest request,
        IUserAccounts accounts)
    {
        var profile = await accounts.CreateAsync(request.Email, request.Password, request.DisplayName);

        return profile is null
            ? TypedResults.Problem("This email is already registered.", statusCode: StatusCodes.Status409Conflict)
            : TypedResults.Created((string?)null, profile);
    }
}
