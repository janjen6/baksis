using System.Net;
using System.Net.Http.Json;
using Baksis.Application.Accounts;

namespace Baksis.IntegrationTests.Accounts;

public sealed class SessionTests(BaksisApiFactory factory) : IDisposable
{
    private readonly HttpClient _client = factory.CreateClient();

    public void Dispose() => _client.Dispose();

    [Fact]
    public async Task Refresh_returns_new_tokens_that_work()
    {
        var first = await _client.StartSessionAsync(factory.Inbox);

        using var response = await _client.RefreshAsync(first.RefreshToken);

        var second = await response.ReadAsync<SessionTokens>();
        Assert.NotEqual(first.RefreshToken, second.RefreshToken);
        using var me = await _client.GetMeAsync(second.AccessToken);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }

    [Fact]
    public async Task Using_a_token_twice_ends_the_session()
    {
        var first = await _client.StartSessionAsync(factory.Inbox);
        using var refresh = await _client.RefreshAsync(first.RefreshToken);
        var second = await refresh.ReadAsync<SessionTokens>();

        using var reused = await _client.RefreshAsync(first.RefreshToken);
        using var afterReuse = await _client.RefreshAsync(second.RefreshToken);

        Assert.Equal(HttpStatusCode.Unauthorized, reused.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, afterReuse.StatusCode);
    }

    [Fact]
    public async Task Token_sent_many_times_at_once_works_once_and_ends_the_session()
    {
        var first = await _client.StartSessionAsync(factory.Inbox);

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 8).Select(_ => _client.RefreshAsync(first.RefreshToken)));

        var winner = Assert.Single(responses, response => response.IsSuccessStatusCode);
        var second = await winner.ReadAsync<SessionTokens>();
        using var afterwards = await _client.RefreshAsync(second.RefreshToken);
        Assert.Equal(HttpStatusCode.Unauthorized, afterwards.StatusCode);
    }

    [Fact]
    public async Task Unknown_token_is_rejected()
    {
        using var response = await _client.RefreshAsync("unknown");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_ends_only_this_session()
    {
        var email = AccountClient.NewEmail();
        await _client.RegisterConfirmedAsync(factory.Inbox, email);
        using var phoneLogin = await _client.LoginAsync(email, AccountClient.Password);
        using var tabletLogin = await _client.LoginAsync(email, AccountClient.Password);
        var phone = await phoneLogin.ReadAsync<SessionTokens>();
        var tablet = await tabletLogin.ReadAsync<SessionTokens>();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout")
        {
            Headers = { Authorization = new("Bearer", phone.AccessToken) },
            Content = JsonContent.Create(new { phone.RefreshToken }),
        };
        using var logout = await _client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        using var phoneRefresh = await _client.RefreshAsync(phone.RefreshToken);
        using var tabletRefresh = await _client.RefreshAsync(tablet.RefreshToken);
        Assert.Equal(HttpStatusCode.Unauthorized, phoneRefresh.StatusCode);
        Assert.Equal(HttpStatusCode.OK, tabletRefresh.StatusCode);
    }
}
