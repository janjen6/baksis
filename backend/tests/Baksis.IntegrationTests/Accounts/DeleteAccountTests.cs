using System.Net;
using Baksis.Application.Accounts;

namespace Baksis.IntegrationTests.Accounts;

public sealed class DeleteAccountTests(BaksisApiFactory factory) : IDisposable
{
    private readonly HttpClient _client = factory.CreateClient();
    private readonly string _email = AccountClient.NewEmail();

    public void Dispose() => _client.Dispose();

    [Fact]
    public async Task Deleted_account_cannot_be_used_and_its_email_is_free_again()
    {
        var session = await StartSessionAsync();

        using var deleted = await DeleteAsync(session.AccessToken, AccountClient.Password);

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        using var me = await _client.GetMeAsync(session.AccessToken);
        using var refresh = await _client.RefreshAsync(session.RefreshToken);
        using var login = await _client.LoginAsync(_email, AccountClient.Password);
        using var registeredAgain = await _client.RegisterAsync(_email);
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
        Assert.Equal(HttpStatusCode.Created, registeredAgain.StatusCode);
    }

    [Fact]
    public async Task Wrong_password_deletes_nothing()
    {
        var session = await StartSessionAsync();

        using var response = await DeleteAsync(session.AccessToken, "wrong password");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var me = await _client.GetMeAsync(session.AccessToken);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }

    [Fact]
    public async Task Guessing_the_password_locks_the_account()
    {
        var session = await StartSessionAsync();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var wrong = await DeleteAsync(session.AccessToken, "wrong password");
        }

        using var response = await DeleteAsync(session.AccessToken, AccountClient.Password);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<SessionTokens> StartSessionAsync()
    {
        await _client.RegisterConfirmedAsync(factory.Inbox, _email);
        using var login = await _client.LoginAsync(_email, AccountClient.Password);
        return await login.ReadAsync<SessionTokens>();
    }

    private Task<HttpResponseMessage> DeleteAsync(string accessToken, string password) =>
        _client.SendAsync(HttpMethod.Post, "/api/v1/users/me/delete", accessToken, new { password });
}
