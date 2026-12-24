using System.Net.Http.Json;
using Baksis.Application.Accounts;

namespace Baksis.IntegrationTests.Accounts;

/// <summary>Sends the account requests that several tests need.</summary>
internal static class AccountClient
{
    public const string Password = "correct horse battery";

    public static string NewEmail() => $"{Guid.NewGuid():N}@example.com";

    public static Task<HttpResponseMessage> RegisterAsync(this HttpClient client, string email) =>
        client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { email, password = Password, displayName = "Ana" },
            TestContext.Current.CancellationToken);

    public static Task<HttpResponseMessage> LoginAsync(this HttpClient client, string email, string password) =>
        client.PostAsJsonAsync(
            "/api/v1/auth/login", new { email, password }, TestContext.Current.CancellationToken);

    /// <summary>Creates a new account and signs it in.</summary>
    public static async Task<SessionTokens> StartSessionAsync(this HttpClient client)
    {
        var email = NewEmail();
        using var registered = await client.RegisterAsync(email);
        using var login = await client.LoginAsync(email, Password);
        return await login.ReadAsync<SessionTokens>();
    }

    public static Task<HttpResponseMessage> RefreshAsync(this HttpClient client, string refreshToken) =>
        client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken }, TestContext.Current.CancellationToken);

    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response) =>
        (await response.EnsureSuccessStatusCode().Content
            .ReadFromJsonAsync<T>(TestContext.Current.CancellationToken))!;

    public static async Task<HttpResponseMessage> GetMeAsync(this HttpClient client, string? accessToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/users/me");
        request.Headers.Authorization = accessToken is null ? null : new("Bearer", accessToken);
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
