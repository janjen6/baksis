using System.Security.Claims;
using Baksis.Api.Authentication;
using Baksis.Application;
using Baksis.Application.Receivers;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Localization;

namespace Baksis.Api.Receivers;

internal static class ReceiverEndpoints
{
    private const string FinishedPage = "OnboardingFinished";
    private const string ExpiredPage = "OnboardingExpired";

    public static void MapReceiverEndpoints(this IEndpointRouteBuilder routes)
    {
        var receiver = routes.MapGroup("/receiver").WithTags("Receiving tips");

        receiver.MapGet("/", GetAsync)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
        receiver.MapPost("/onboarding", StartOnboardingAsync)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        // Stripe opens these in the browser, where nobody is signed in. They only tell the user to go back to the app.
        receiver.MapGet("/onboarding/finished", (IStringLocalizer<Texts> texts) =>
                TypedResults.Text(texts["You can close this page and go back to the Bakšiš app."]))
            .WithName(FinishedPage).AllowAnonymous().ExcludeFromDescription();
        receiver.MapGet("/onboarding/expired", (IStringLocalizer<Texts> texts) =>
                TypedResults.Text(texts["This link has expired. Go back to the Bakšiš app and try again."]))
            .WithName(ExpiredPage).AllowAnonymous().ExcludeFromDescription();

        routes.MapPost("/webhooks/stripe-accounts", ReceiveEventAsync)
            .WithTags("Webhooks")
            .AllowAnonymous()
            .ProducesProblem(StatusCodes.Status400BadRequest);
    }

    private static async Task<Ok<Receiver>> GetAsync(ClaimsPrincipal principal, ReceiverService receivers) =>
        TypedResults.Ok(new Receiver(await receivers.GetStatusAsync(principal.GetUserId())));

    private static async Task<Results<Ok<OnboardingLink>, UnauthorizedHttpResult>> StartOnboardingAsync(
        ClaimsPrincipal principal,
        HttpContext context,
        LinkGenerator links,
        ReceiverService receivers)
    {
        var pages = new OnboardingPages(
            links.GetUriByName(context, FinishedPage)!,
            links.GetUriByName(context, ExpiredPage)!);

        // A token stays valid for a few minutes after its account is deleted.
        var url = await receivers.StartOnboardingAsync(principal.GetUserId(), pages);
        return url is null ? TypedResults.Unauthorized() : TypedResults.Ok(new OnboardingLink(url));
    }

    private static async Task<Results<NoContent, BadRequest>> ReceiveEventAsync(
        HttpRequest request,
        IReceiverGateway gateway,
        ReceiverService receivers)
    {
        // The signature covers the exact text, so read it raw instead of as JSON.
        using var reader = new StreamReader(request.Body);
        var body = await reader.ReadToEndAsync(request.HttpContext.RequestAborted);
        if (!gateway.TryReadEvent(body, request.Headers["Stripe-Signature"], out var stripeAccountId))
        {
            return TypedResults.BadRequest();
        }

        if (stripeAccountId is not null)
        {
            await receivers.RefreshAsync(stripeAccountId);
        }

        return TypedResults.NoContent();
    }
}
