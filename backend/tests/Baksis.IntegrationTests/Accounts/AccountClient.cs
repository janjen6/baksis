using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Baksis.Application.Accounts;

namespace Baksis.IntegrationTests.Accounts;

/// <summary>Sends the account requests that several tests need.</summary>
internal static class AccountClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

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

    public static Task<HttpResponseMessage> ConfirmEmailAsync(this HttpClient client, string email, string code) =>
        client.PostAsJsonAsync(
            "/api/v1/auth/confirm-email", new { email, code }, TestContext.Current.CancellationToken);

    /// <summary>Creates a new account and confirms its email with the code from the inbox.</summary>
    public static async Task<UserProfile> RegisterConfirmedAsync(
        this HttpClient client, TestInbox inbox, string email)
    {
        using var registered = await client.RegisterAsync(email);
        using var confirmed = await client.ConfirmEmailAsync(email, await inbox.ReadCodeAsync(email));
        confirmed.EnsureSuccessStatusCode();
        return await registered.ReadAsync<UserProfile>();
    }

    /// <summary>Creates a new account and signs it in.</summary>
    public static async Task<SessionTokens> StartSessionAsync(this HttpClient client, TestInbox inbox)
    {
        var email = NewEmail();
        await client.RegisterConfirmedAsync(inbox, email);
        using var login = await client.LoginAsync(email, Password);
        return await login.ReadAsync<SessionTokens>();
    }

    public static Task<HttpResponseMessage> RefreshAsync(this HttpClient client, string refreshToken) =>
        client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken }, TestContext.Current.CancellationToken);

    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response) =>
        (await response.EnsureSuccessStatusCode().Content
            .ReadFromJsonAsync<T>(JsonOptions, TestContext.Current.CancellationToken))!;

    public static Task<HttpResponseMessage> GetMeAsync(this HttpClient client, string? accessToken) =>
        client.GetAsync("/api/v1/users/me", accessToken);

    public static Task<HttpResponseMessage> GetAsync(this HttpClient client, string path, string? accessToken) =>
        client.SendAsync(HttpMethod.Get, path, accessToken);

    public static async Task<HttpResponseMessage> SendAsync(
        this HttpClient client, HttpMethod method, string path, string? accessToken, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = accessToken is null ? null : new("Bearer", accessToken);
        request.Content = body is null ? null : JsonContent.Create(body);
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
