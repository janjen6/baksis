using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Stripe;

namespace Baksis.IntegrationTests;

/// <summary>
/// Answers the few Stripe calls that the API makes, so tests need neither a Stripe account nor the internet.
/// It shows what the API sends and how it reacts. It does not prove that the real Stripe accepts the request.
/// </summary>
public sealed class FakeStripe : IAsyncDisposable
{
    public const string WebhookSecret = "whsec_fake";

    private readonly ConcurrentDictionary<string, FakeAccount> _accountsByIdempotencyKey = new();
    private readonly WebApplication _server;

    public FakeStripe()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        _server = builder.Build();
        _server.Urls.Add("http://127.0.0.1:0");

        _server.MapPost("/v2/core/accounts", (HttpRequest request, JsonObject body) =>
        {
            var key = request.Headers["Idempotency-Key"].ToString();
            return ToJson(_accountsByIdempotencyKey.GetOrAdd(key, _ => new FakeAccount($"acct_{Guid.NewGuid():N}", body)));
        });
        _server.MapGet("/v2/core/accounts/{id}", (HttpRequest request, string id) =>
        {
            // Like the real Stripe, leave the configuration empty unless the request asks for it.
            var includesMerchant = request.Query.Any(parameter =>
                parameter.Key.StartsWith("include") && parameter.Value.Contains("configuration.merchant"));
            return ToJson(Accounts.Single(account => account.Id == id), includesMerchant);
        });
        _server.MapPost("/v2/core/account_links", (JsonObject body) => Results.Json(new
        {
            @object = "v2.core.account_link",
            account = (string?)body["account"],
            url = $"https://connect.stripe.test/{body["account"]}?return={body["use_case"]!["account_onboarding"]!["return_url"]}",
        }));
    }

    public string Address => _server.Urls.Single();

    private IEnumerable<FakeAccount> Accounts => _accountsByIdempotencyKey.Values;

    public Task StartAsync() => _server.StartAsync();

    public ValueTask DisposeAsync() => _server.DisposeAsync();

    public FakeAccount FindByEmail(string email) =>
        Accounts.Single(account => (string?)account.Request["contact_email"] == email);

    /// <summary>Builds the event that Stripe sends when it allows or stops card payments, with a valid signature.</summary>
    public static (string Body, string Signature) CreateEvent(string accountId)
    {
        var body = JsonSerializer.Serialize(new
        {
            id = "evt_fake",
            @object = "v2.core.event",
            type = "v2.core.account[configuration.merchant].capability_status_updated",
            created = DateTimeOffset.UtcNow,
            livemode = false,
            related_object = new
            {
                id = accountId,
                type = "v2.core.account",
                url = $"/v2/core/accounts/{accountId}",
            },
        });
        return (body, EventUtility.GenerateSignatureHeader(body, WebhookSecret));
    }

    private static IResult ToJson(FakeAccount account, bool includesMerchant = false) => Results.Json(new
    {
        id = account.Id,
        @object = "v2.core.account",
        configuration = includesMerchant
            ? new { merchant = new { capabilities = new { card_payments = new { status = account.CardPayments } } } }
            : null,
    });
}
