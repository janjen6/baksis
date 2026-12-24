using System.Net;
using Baksis.Api.Admin;
using Baksis.Application;
using Baksis.Application.Accounts;
using Baksis.IntegrationTests.Accounts;

namespace Baksis.IntegrationTests.Admin;

public sealed class AdminUsersTests(BaksisApiFactory factory) : IDisposable
{
    private const string Path = "/api/v1/admin/users";

    private readonly HttpClient _client = factory.CreateClient();

    public void Dispose() => _client.Dispose();

    [Fact]
    public async Task Request_without_a_token_gets_401_and_a_regular_user_gets_403()
    {
        var user = await _client.StartSessionAsync(factory.Inbox);

        using var anonymous = await _client.GetAsync(Path, accessToken: null);
        using var regular = await _client.GetAsync(Path, user.AccessToken);

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, regular.StatusCode);
    }

    [Fact]
    public async Task Admin_sees_accounts_page_by_page()
    {
        var accessToken = await SignInAsAdminAsync();

        // Page 2 goes first. Other tests add accounts meanwhile, and those only make page 1 newer.
        using var secondResponse = await _client.GetAsync($"{Path}?page=2&pageSize=1", accessToken);
        using var firstResponse = await _client.GetAsync($"{Path}?page=1&pageSize=1", accessToken);

        var first = await firstResponse.ReadAsync<Page<AccountSummary>>();
        var second = await secondResponse.ReadAsync<Page<AccountSummary>>();
        Assert.True(first.TotalCount >= 2);
        Assert.True(Assert.Single(first.Items).CreatedAt > Assert.Single(second.Items).CreatedAt);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    public async Task Page_outside_the_limits_is_rejected(string query)
    {
        var accessToken = await SignInAsAdminAsync();

        using var response = await _client.GetAsync($"{Path}?{query}", accessToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Command_reports_an_unknown_email()
    {
        Assert.Equal(1, await MakeAdminCommand.RunAsync(factory.Services, AccountClient.NewEmail()));
    }

    private async Task<string> SignInAsAdminAsync()
    {
        var regular = await _client.StartSessionAsync(factory.Inbox);
        using var me = await _client.GetMeAsync(regular.AccessToken);
        var profile = await me.ReadAsync<UserProfile>();
        Assert.Equal(0, await MakeAdminCommand.RunAsync(factory.Services, profile.Email));

        // The first token still says User. A refresh brings the new role.
        using var refresh = await _client.RefreshAsync(regular.RefreshToken);
        return (await refresh.ReadAsync<SessionTokens>()).AccessToken;
    }
}
