using System.Net;
using System.Text;
using Baksis.Api.Receivers;
using Baksis.Application.Accounts;
using Baksis.Application.Receivers;
using Baksis.Domain.Receivers;
using Baksis.Infrastructure.Persistence;
using Baksis.IntegrationTests.Accounts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Baksis.IntegrationTests.Receivers;

public sealed class ReceiverTests(BaksisApiFactory factory) : IDisposable
{
    private const string ReceiverPath = "/api/v1/receiver";
    private const string OnboardingPath = "/api/v1/receiver/onboarding";
    private const string WebhookPath = "/api/v1/webhooks/stripe-accounts";

    private readonly HttpClient _client = factory.CreateClient();

    public void Dispose() => _client.Dispose();

    [Fact]
    public async Task User_turns_on_receiving_tips()
    {
        var (session, email) = await StartSessionAsync();
        Assert.Equal(ReceiverStatus.NotStarted, await GetStatusAsync(session));

        var url = await StartOnboardingAsync(session);

        var account = factory.Stripe.FindByEmail(email);
        Assert.StartsWith($"https://connect.stripe.test/{account.Id}", url);
        Assert.Equal(ReceiverStatus.Pending, await GetStatusAsync(session));

        account.CardPayments = "active";
        Assert.Equal(ReceiverStatus.Active, await GetStatusAsync(session));
    }

    [Fact]
    public async Task Stripe_takes_its_fees_and_the_risk_from_the_user_account()
    {
        var (session, email) = await StartSessionAsync();

        await StartOnboardingAsync(session);

        var request = factory.Stripe.FindByEmail(email).Request;
        var responsibilities = request["defaults"]!["responsibilities"]!;
        Assert.Equal("stripe", (string?)responsibilities["fees_collector"]);
        Assert.Equal("stripe", (string?)responsibilities["losses_collector"]);
        Assert.Equal("at", (string?)request["identity"]!["country"]);
        Assert.True((bool?)request["configuration"]!["merchant"]!["capabilities"]!["card_payments"]!["requested"]);
    }

    [Fact]
    public async Task Starting_many_times_opens_only_one_account()
    {
        var (session, email) = await StartSessionAsync();

        await Task.WhenAll(StartOnboardingAsync(session), StartOnboardingAsync(session));
        await StartOnboardingAsync(session);

        // FindByEmail fails when Stripe has two accounts with this email.
        var account = factory.Stripe.FindByEmail(email);
        Assert.Equal(account.Id, (await FindReceiverAsync(account.Id))?.StripeAccountId);
    }

    [Fact]
    public async Task When_saving_failed_the_next_try_gets_the_same_Stripe_account()
    {
        var gateway = factory.Services.GetRequiredService<IReceiverGateway>();
        var userId = Guid.NewGuid();

        var first = await gateway.CreateAccountAsync(userId, "ana@example.com");
        var second = await gateway.CreateAccountAsync(userId, "ana@example.com");

        Assert.Equal(first, second);
    }

    [Fact]
    public async Task Webhook_saves_that_Stripe_stopped_an_active_account()
    {
        var (session, email) = await StartSessionAsync();
        await StartOnboardingAsync(session);
        var account = factory.Stripe.FindByEmail(email);
        account.CardPayments = "active";
        Assert.Equal(ReceiverStatus.Active, await GetStatusAsync(session));

        account.CardPayments = "restricted";
        var (body, signature) = FakeStripe.CreateEvent(account.Id);
        using var response = await SendEventAsync(body, signature);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False((await FindReceiverAsync(account.Id))!.CanReceiveTips);
    }

    [Fact]
    public async Task Webhook_about_an_unknown_account_is_accepted()
    {
        var (body, signature) = FakeStripe.CreateEvent("acct_unknown");

        using var response = await SendEventAsync(body, signature);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Webhook_that_Stripe_did_not_sign_is_rejected()
    {
        var (body, signature) = FakeStripe.CreateEvent("acct_1");

        using var unsigned = await SendEventAsync(body, signature: null);
        using var changed = await SendEventAsync(body.Replace("acct_1", "acct_2"), signature);

        Assert.Equal(HttpStatusCode.BadRequest, unsigned.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, changed.StatusCode);
    }

    [Fact]
    public async Task Without_Stripe_keys_the_API_works_but_tips_cannot_be_turned_on()
    {
        var (session, _) = await StartSessionAsync();
        await using var withoutKeys = factory.WithWebHostBuilder(builder => builder
            .UseSetting("Stripe:SecretKey", "")
            .UseSetting("Stripe:WebhookSecret", ""));
        using var client = withoutKeys.CreateClient();

        using var status = await client.GetAsync(ReceiverPath, session.AccessToken);
        using var onboarding = await client.SendAsync(HttpMethod.Post, OnboardingPath, session.AccessToken);
        using var webhook = await client.PostAsync(
            WebhookPath, new StringContent("{}"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, status.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, onboarding.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, webhook.StatusCode);
    }

    [Fact]
    public async Task Deleting_the_account_deletes_the_link_to_Stripe()
    {
        var (session, email) = await StartSessionAsync();
        await StartOnboardingAsync(session);

        using var deleted = await _client.SendAsync(
            HttpMethod.Post,
            "/api/v1/users/me/delete",
            session.AccessToken,
            new { password = AccountClient.Password });

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Null(await FindReceiverAsync(factory.Stripe.FindByEmail(email).Id));

        // The access token still works for a few minutes. It must not open another Stripe account.
        using var again = await _client.SendAsync(HttpMethod.Post, OnboardingPath, session.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, again.StatusCode);
    }

    [Fact]
    public async Task Stripe_sends_the_user_to_a_page_that_needs_no_sign_in()
    {
        var (session, _) = await StartSessionAsync();
        var url = await StartOnboardingAsync(session);

        var page = await _client.GetStringAsync(
            new Uri(url).Query.Replace("?return=", ""), TestContext.Current.CancellationToken);

        Assert.Equal("You can close this page and go back to the Bakšiš app.", page);
    }

    private async Task<(SessionTokens Session, string Email)> StartSessionAsync()
    {
        var email = AccountClient.NewEmail();
        await _client.RegisterConfirmedAsync(factory.Inbox, email);
        using var login = await _client.LoginAsync(email, AccountClient.Password);
        return (await login.ReadAsync<SessionTokens>(), email);
    }

    private async Task<ReceiverStatus> GetStatusAsync(SessionTokens session)
    {
        using var response = await _client.GetAsync(ReceiverPath, session.AccessToken);
        return (await response.ReadAsync<Receiver>()).Status;
    }

    private async Task<string> StartOnboardingAsync(SessionTokens session)
    {
        using var response = await _client.SendAsync(HttpMethod.Post, OnboardingPath, session.AccessToken);
        return (await response.ReadAsync<OnboardingLink>()).Url;
    }

    private async Task<HttpResponseMessage> SendEventAsync(string body, string? signature)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, WebhookPath)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        if (signature is not null)
        {
            request.Headers.Add("Stripe-Signature", signature);
        }

        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private async Task<ReceiverAccount?> FindReceiverAsync(string stripeAccountId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<BaksisDbContext>().ReceiverAccounts
            .SingleOrDefaultAsync(
                receiver => receiver.StripeAccountId == stripeAccountId, TestContext.Current.CancellationToken);
    }
}
