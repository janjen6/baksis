using Baksis.Api.Authentication;
using Baksis.Api.Validation;
using Baksis.Application;
using Baksis.Application.Accounts;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Baksis.Api.Admin;

internal static class AdminEndpoints
{
    public static void MapAdminEndpoints(this IEndpointRouteBuilder routes)
    {
        // The policy is on the group, so an endpoint added later is protected too.
        var admin = routes.MapGroup("/admin")
            .WithTags("Admin")
            .RequireAuthorization(Policies.Admin)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        admin.MapGet("/users", GetUsersAsync).WithValidation<PageRequest>();
    }

    private static async Task<Ok<Page<AccountSummary>>> GetUsersAsync(
        [AsParameters] PageRequest request,
        IUserAccounts accounts) =>
        TypedResults.Ok(await accounts.ListAsync(request.Page, request.PageSize));
}
