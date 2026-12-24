using System.Net;
using System.Net.Http.Json;
using Baksis.Application.Accounts;

namespace Baksis.IntegrationTests.Accounts;

public sealed class ResetPasswordTests(BaksisApiFactory factory) : IDisposable
{
    private const string NewPassword = "a completely new one";

    private readonly HttpClient _client = factory.CreateClient();
    private readonly string _email = AccountClient.NewEmail();

    public void Dispose() => _client.Dispose();

    [Fact]
    public async Task Reset_changes_the_password_and_ends_every_session()
    {
        await _client.RegisterConfirmedAsync(factory.Inbox, _email);
        using var login = await _client.LoginAsync(_email, AccountClient.Password);
        var session = await login.ReadAsync<SessionTokens>();

        using var reset = await ResetAsync(await RequestCodeAsync());

        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
        using var refresh = await _client.RefreshAsync(session.RefreshToken);
        using var oldPassword = await _client.LoginAsync(_email, AccountClient.Password);
        using var newPassword = await _client.LoginAsync(_email, NewPassword);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, oldPassword.StatusCode);
        Assert.Equal(HttpStatusCode.OK, newPassword.StatusCode);
    }

    [Fact]
    public async Task Code_works_once_even_when_sent_many_times_at_once()
    {
        await _client.RegisterConfirmedAsync(factory.Inbox, _email);
        var code = await RequestCodeAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => ResetAsync(code)));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.NoContent);
        Assert.Equal(7, responses.Count(response => response.StatusCode == HttpStatusCode.BadRequest));
    }

    [Fact]
    public async Task Reset_unlocks_and_confirms_the_account()
    {
        using var registered = await _client.RegisterAsync(_email);
        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var wrong = await _client.LoginAsync(_email, "wrong password");
        }

        using var reset = await ResetAsync(await RequestCodeAsync());
        using var login = await _client.LoginAsync(_email, NewPassword);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task Code_for_confirming_the_email_does_not_reset_the_password()
    {
        using var registered = await _client.RegisterAsync(_email);

        using var reset = await ResetAsync(await factory.Inbox.ReadCodeAsync(_email));

        // Still 403, so the failed attempt did not confirm the account either.
        using var login = await _client.LoginAsync(_email, AccountClient.Password);
        Assert.Equal(HttpStatusCode.BadRequest, reset.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, login.StatusCode);
    }

    [Fact]
    public async Task Unknown_email_gets_the_same_answer_and_no_email()
    {
        using var response = await ForgotAsync();

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(0, await factory.Inbox.CountAsync(_email));
    }

    private async Task<string> RequestCodeAsync()
    {
        using var response = await ForgotAsync();
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        return await factory.Inbox.ReadCodeAsync(_email);
    }

    private Task<HttpResponseMessage> ForgotAsync() => _client.PostAsJsonAsync(
        "/api/v1/auth/forgot-password", new { email = _email }, TestContext.Current.CancellationToken);

    private Task<HttpResponseMessage> ResetAsync(string code) => _client.PostAsJsonAsync(
        "/api/v1/auth/reset-password",
        new { email = _email, code, newPassword = NewPassword },
        TestContext.Current.CancellationToken);
}
