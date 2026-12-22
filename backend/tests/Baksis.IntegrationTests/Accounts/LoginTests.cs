using System.Net;
using System.Net.Http.Json;
using Baksis.Application.Accounts;
using Microsoft.AspNetCore.Mvc;

namespace Baksis.IntegrationTests.Accounts;

public sealed class LoginTests(BaksisApiFactory factory) : IDisposable
{
    private readonly HttpClient _client = factory.CreateClient();
    private readonly string _email = AccountClient.NewEmail();

    public void Dispose() => _client.Dispose();

    [Fact]
    public async Task Access_token_from_login_opens_the_profile()
    {
        using var registered = await _client.RegisterAsync(_email);
        using var login = await _client.LoginAsync(_email, AccountClient.Password);
        var accessToken = await login.ReadAsync<AccessToken>();

        using var response = await _client.GetMeAsync(accessToken.Token);

        Assert.Equal(await registered.ReadAsync<UserProfile>(), await response.ReadAsync<UserProfile>());
    }

    [Fact]
    public async Task Wrong_password_and_unknown_email_get_the_same_answer()
    {
        using var registered = await _client.RegisterAsync(_email);

        using var wrongPassword = await _client.LoginAsync(_email, "wrong password");
        using var unknownEmail = await _client.LoginAsync(AccountClient.NewEmail(), AccountClient.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        Assert.Equal(await ReadDetailAsync(wrongPassword), await ReadDetailAsync(unknownEmail));
    }

    [Fact]
    public async Task Account_is_locked_after_five_wrong_passwords()
    {
        using var registered = await _client.RegisterAsync(_email);
        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var wrong = await _client.LoginAsync(_email, "wrong password");
        }

        using var response = await _client.LoginAsync(_email, AccountClient.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static async Task<string?> ReadDetailAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ProblemDetails>(
            TestContext.Current.CancellationToken))!.Detail;
}
