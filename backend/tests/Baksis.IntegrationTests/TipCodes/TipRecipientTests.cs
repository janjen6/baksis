using System.Net;
using Baksis.Api.TipCodes;
using Baksis.Application.Accounts;
using Baksis.Application.TipCodes;
using Baksis.Infrastructure.Persistence;
using Baksis.IntegrationTests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Baksis.IntegrationTests.TipCodes;

public sealed class TipRecipientTests(BaksisApiFactory factory) : IDisposable
{
    private readonly HttpClient _client = factory.CreateClient();

    public void Dispose() => _client.Dispose();

    [Fact]
    public async Task Guest_without_an_account_sees_only_the_name_behind_a_QR()
    {
        var code = await GetCodeAsync(await _client.StartSessionAsync(factory.Inbox));

        using var response = await FindAsync(code);

        var json = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Equal("""{"displayName":"Ana","canReceiveTips":false}""", json);
    }

    [Fact]
    public async Task Recipient_who_finished_with_Stripe_can_receive_tips()
    {
        var email = AccountClient.NewEmail();
        await _client.RegisterConfirmedAsync(factory.Inbox, email);
        using var login = await _client.LoginAsync(email, AccountClient.Password);
        var session = await login.ReadAsync<SessionTokens>();
        using var onboarding = await _client.SendAsync(
            HttpMethod.Post, "/api/v1/receiver/onboarding", session.AccessToken);
        factory.Stripe.FindByEmail(email).CardPayments = "active";
        using var status = await _client.GetAsync("/api/v1/receiver", session.AccessToken);

        using var response = await FindAsync(await GetCodeAsync(session));

        Assert.True((await response.ReadAsync<TipRecipient>()).CanReceiveTips);
    }

    [Fact]
    public async Task Deactivated_code_is_not_found()
    {
        var code = await GetCodeAsync(await _client.StartSessionAsync(factory.Inbox));
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<BaksisDbContext>();
            var tipCode = await dbContext.TipCodes.SingleAsync(
                tipCode => tipCode.Code == code, TestContext.Current.CancellationToken);
            tipCode.Deactivate();
            await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        using var response = await FindAsync(code);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_code_is_not_found_and_says_why()
    {
        using var response = await FindAsync("zzzzzzzz");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains(
            "This QR code is not valid.",
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    private Task<HttpResponseMessage> FindAsync(string code) =>
        _client.GetAsync($"/api/v1/tip-codes/{code}", TestContext.Current.CancellationToken);

    private async Task<string> GetCodeAsync(SessionTokens session)
    {
        using var response = await _client.GetAsync("/api/v1/users/me/qr", session.AccessToken);
        return (await response.ReadAsync<PersonalQr>()).Link.Split('/')[^1];
    }
}
