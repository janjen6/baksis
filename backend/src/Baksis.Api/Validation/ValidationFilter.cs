using Baksis.Application;
using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Baksis.Api.Validation;

/// <summary>Runs the validator for the request body before the endpoint and returns 400 with all errors.</summary>
internal sealed class ValidationFilter<TRequest>(IValidator<TRequest> validator) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var request = context.Arguments.OfType<TRequest>().Single();
        var result = await validator.ValidateAsync(request, context.HttpContext.RequestAborted);

        return result.IsValid ? await next(context) : TypedResults.ValidationProblem(result.ToDictionary());
    }
}

internal static class ValidationFilterExtensions
{
    /// <summary>FluentValidation translates its messages, but it does not know our field names.</summary>
    public static void UseTranslatedFieldNames(this WebApplication app)
    {
        var texts = app.Services.GetRequiredService<IStringLocalizer<Texts>>();

        // For null, FluentValidation splits the name itself: "DisplayName" becomes "Display Name".
        ValidatorOptions.Global.DisplayNameResolver = (_, member, _) =>
            member is not null && texts[member.Name] is { ResourceNotFound: false } text ? text.Value : null;
    }

    public static RouteHandlerBuilder WithValidation<TRequest>(this RouteHandlerBuilder builder) =>
        builder.AddEndpointFilter<ValidationFilter<TRequest>>().ProducesValidationProblem();
}
