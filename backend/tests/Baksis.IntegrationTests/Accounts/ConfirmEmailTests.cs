using System.Net;
using System.Net.Http.Json;

namespace Baksis.IntegrationTests.Accounts;

public sealed class ConfirmEmailTests(BaksisApiFactory factory) : IDisposable
{
    private readonly HttpClient _client = factory.CreateClient();
    private readonly string _email = AccountClient.NewEmail();

    public void Dispose() => _client.Dispose();

    [Fact]
    public async Task Sign_in_works_only_after_the_email_is_confirmed()
    {
        using var registered = await _client.RegisterAsync(_email);
        using var before = await _client.LoginAsync(_email, AccountClient.Password);

        using var confirmed = await _client.ConfirmEmailAsync(_email, await factory.Inbox.ReadCodeAsync(_email));
        using var after = await _client.LoginAsync(_email, AccountClient.Password);

        Assert.Equal(HttpStatusCode.Forbidden, before.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, confirmed.StatusCode);
        Assert.Equal(HttpStatusCode.OK, after.StatusCode);
    }

    [Fact]
    public async Task Unconfirmed_account_with_a_wrong_password_gets_the_usual_answer()
    {
        using var registered = await _client.RegisterAsync(_email);

        using var response = await _client.LoginAsync(_email, "wrong password");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Wrong_code_and_code_of_another_account_are_rejected()
    {
        var otherEmail = AccountClient.NewEmail();
        using var registered = await _client.RegisterAsync(_email);
        using var otherRegistered = await _client.RegisterAsync(otherEmail);

        using var wrong = await _client.ConfirmEmailAsync(_email, "AAAA-AAAA");
        using var foreign = await _client.ConfirmEmailAsync(_email, await factory.Inbox.ReadCodeAsync(otherEmail));

        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, foreign.StatusCode);
    }

    [Fact]
    public async Task Second_email_is_not_sent_right_after_the_first()
    {
        using var registered = await _client.RegisterAsync(_email);

        using var known = await ResendAsync(_email);
        using var unknown = await ResendAsync(AccountClient.NewEmail());

        Assert.Equal(HttpStatusCode.Accepted, known.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, unknown.StatusCode);
        Assert.Equal(1, await factory.Inbox.CountAsync(_email));
    }

    private Task<HttpResponseMessage> ResendAsync(string email) => _client.PostAsJsonAsync(
        "/api/v1/auth/resend-confirmation", new { email }, TestContext.Current.CancellationToken);
}
