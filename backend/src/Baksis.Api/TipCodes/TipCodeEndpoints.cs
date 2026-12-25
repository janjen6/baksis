using System.Security.Claims;
using Baksis.Api.Authentication;
using Baksis.Application;
using Baksis.Application.TipCodes;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace Baksis.Api.TipCodes;

internal static class TipCodeEndpoints
{
    public static void MapTipCodeEndpoints(this IEndpointRouteBuilder routes)
    {
        var tipCodes = routes.MapGroup("").WithTags("Tip codes");

        tipCodes.MapGet("/users/me/qr", GetMyQrAsync).ProducesProblem(StatusCodes.Status401Unauthorized);

        // A guest without an account will also open a scanned link, in the browser.
        tipCodes.MapGet("/tip-codes/{code}", FindRecipientAsync)
            .AllowAnonymous()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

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

    private static async Task<Results<Ok<TipRecipient>, ProblemHttpResult>> FindRecipientAsync(
        string code,
        TipRecipientService recipients,
        IStringLocalizer<Texts> texts) =>
        await recipients.FindAsync(code) is { } recipient
            ? TypedResults.Ok(recipient)
            : TypedResults.Problem(
                texts["This QR code is not valid."], statusCode: StatusCodes.Status404NotFound);
}
