using System.Net;
using Baksis.Api.TipCodes;
using Baksis.Infrastructure.Persistence;
using Baksis.IntegrationTests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Baksis.IntegrationTests.TipCodes;

public sealed class PersonalQrTests(BaksisApiFactory factory) : IDisposable
{
    private const string Path = "/api/v1/users/me/qr";

    private readonly HttpClient _client = factory.CreateClient();

    public void Dispose() => _client.Dispose();

    [Fact]
    public async Task User_always_gets_the_same_link()
    {
        var session = await _client.StartSessionAsync(factory.Inbox);

        var first = await GetLinkAsync(session.AccessToken);
        var second = await GetLinkAsync(session.AccessToken);

        Assert.Matches("^baksis://t/[1-9A-Za-z]{8}$", first);
        Assert.Equal(first, second);
    }

    [Fact]
    public async Task Different_users_get_different_links()
    {
        var ana = await _client.StartSessionAsync(factory.Inbox);
        var marko = await _client.StartSessionAsync(factory.Inbox);

        Assert.NotEqual(await GetLinkAsync(ana.AccessToken), await GetLinkAsync(marko.AccessToken));
    }

    [Fact]
    public async Task Signed_out_caller_gets_no_link()
    {
        using var response = await _client.GetAsync(Path, accessToken: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Deleting_the_account_deletes_its_code_for_good()
    {
        var session = await _client.StartSessionAsync(factory.Inbox);
        var code = (await GetLinkAsync(session.AccessToken)).Split('/')[^1];

        using var deleted = await _client.SendAsync(
            HttpMethod.Post,
            "/api/v1/users/me/delete",
            session.AccessToken,
            new { password = AccountClient.Password });

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        await using var scope = factory.Services.CreateAsyncScope();
        Assert.False(await scope.ServiceProvider.GetRequiredService<BaksisDbContext>()
            .TipCodes.AnyAsync(tipCode => tipCode.Code == code, TestContext.Current.CancellationToken));

        // The access token still works for a few minutes. It must not create a new code.
        using var qr = await _client.GetAsync(Path, session.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, qr.StatusCode);
    }

    private async Task<string> GetLinkAsync(string accessToken)
    {
        using var response = await _client.GetAsync(Path, accessToken);
        return (await response.ReadAsync<PersonalQr>()).Link;
    }
}
