using System.Net;
using Baksis.Application.Accounts;

namespace Baksis.IntegrationTests.Accounts;

public sealed class ProfileTests(BaksisApiFactory factory) : IDisposable
{
    private const string Path = "/api/v1/users/me";

    private readonly HttpClient _client = factory.CreateClient();

    public void Dispose() => _client.Dispose();

    [Fact]
    public async Task User_changes_the_display_name()
    {
        var session = await _client.StartSessionAsync(factory.Inbox);

        using var changed = await ChangeNameAsync(session.AccessToken, "Ana Marija");

        Assert.Equal("Ana Marija", (await changed.ReadAsync<UserProfile>()).DisplayName);
        using var me = await _client.GetMeAsync(session.AccessToken);
        Assert.Equal("Ana Marija", (await me.ReadAsync<UserProfile>()).DisplayName);
    }

    [Theory]
    [InlineData(" ")]
    [InlineData("a name that goes on and on, a name that goes on and on, a name that goes on and on, a name that goes on")]
    public async Task Empty_or_too_long_name_is_rejected(string displayName)
    {
        var session = await _client.StartSessionAsync(factory.Inbox);

        using var response = await ChangeNameAsync(session.AccessToken, displayName);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private Task<HttpResponseMessage> ChangeNameAsync(string accessToken, string displayName) =>
        _client.SendAsync(HttpMethod.Patch, Path, accessToken, new { displayName });
}
