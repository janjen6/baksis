using System.Text.Json.Serialization;
using Baksis.Api.Accounts;
using Baksis.Api.Admin;
using Baksis.Api.Authentication;
using Baksis.Api.Receivers;
using Baksis.Api.TipCodes;
using Baksis.Api.Validation;
using Baksis.Application;
using Baksis.Application.Receivers;
using Baksis.Infrastructure;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecurityTransformer>());
builder.Services.AddProblemDetails();

// Send enums as names, because a number such as 2 says nothing to the reader.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Only a browser needs this. A phone app may call any API.
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
    .AllowAnyHeader()
    .AllowAnyMethod()));

builder.Services.AddLocalization();
builder.Services.AddJwtAuthentication();
builder.Services.AddOptions<TipLinkOptions>()
    .BindConfiguration(TipLinkOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddApplication();
builder.Services.AddInfrastructure();

var app = builder.Build();

if (args is [MakeAdminCommand.Name, var email])
{
    return await MakeAdminCommand.RunAsync(app.Services, email);
}

app.UseTranslatedFieldNames();
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    // A body that is not valid JSON is the caller's mistake, so it is not a 500.
    // When Stripe is the problem, 503 tells the app that trying again later can help.
    StatusCodeSelector = exception => exception switch
    {
        BadHttpRequestException badRequest => badRequest.StatusCode,
        PaymentProviderException => StatusCodes.Status503ServiceUnavailable,
        _ => StatusCodes.Status500InternalServerError,
    },
});
app.UseStatusCodePages();

// The language comes from the Accept-Language header. English is for everyone who does not ask for German.
app.UseRequestLocalization("en", "de");
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

// Live: the process responds. Ready: PostgreSQL and Redis respond too.
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains(Baksis.Infrastructure.DependencyInjection.ReadyTag),
});

// Every endpoint needs a signed-in user unless it says AllowAnonymous.
var api = app.MapGroup("/api/v1").RequireAuthorization();
api.MapAuthEndpoints();
api.MapUserEndpoints();
api.MapTipCodeEndpoints();
api.MapReceiverEndpoints();
api.MapAdminEndpoints();

app.Run();
return 0;
