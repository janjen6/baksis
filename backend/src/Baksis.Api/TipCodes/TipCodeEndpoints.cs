using System.Security.Claims;
using Baksis.Api.Authentication;
using Baksis.Application.TipCodes;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace Baksis.Api.TipCodes;

internal static class TipCodeEndpoints
{
    public static void MapTipCodeEndpoints(this IEndpointRouteBuilder routes) =>
        routes.MapGroup("/users")
            .WithTags("Tip codes")
            .MapGet("/me/qr", GetMyQrAsync)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

    private static async Task<Results<Ok<PersonalQr>, UnauthorizedHttpResult>> GetMyQrAsync(
        ClaimsPrincipal principal,
        TipCodeService tipCodes,
        IOptions<TipLinkOptions> links)
    {
        // A token stays valid for a few minutes after its account is deleted.
        var code = await tipCodes.GetOrCreateForUserAsync(principal.GetUserId());
        return code is null
            ? TypedResults.Unauthorized()
            : TypedResults.Ok(new PersonalQr(links.Value.GetLink(code)));
    }
}
