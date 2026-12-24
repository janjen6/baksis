using System.Net.Http.Json;
using Baksis.IntegrationTests.Accounts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Baksis.IntegrationTests;

public sealed class LanguageTests(BaksisApiFactory factory) : IDisposable
{
    private readonly HttpClient _client = factory.CreateClient();

    public void Dispose() => _client.Dispose();

    [Theory]
    [InlineData("de-AT", "E-Mail oder Passwort ist falsch.")]
    [InlineData("en", "Wrong email or password.")]
    [InlineData("sr", "Wrong email or password.")]
    public async Task Error_is_in_the_language_of_the_request(string language, string expected)
    {
        _client.DefaultRequestHeaders.AcceptLanguage.ParseAdd(language);

        using var response = await _client.LoginAsync(AccountClient.NewEmail(), "wrong password");

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(TestContext.Current.CancellationToken);
        Assert.Equal(expected, problem!.Detail);
    }

    [Theory]
    [InlineData("de", "'Anzeigename' darf nicht leer sein.")]
    [InlineData("en", "'Display Name' must not be empty.")]
    [InlineData("sr", "'Display Name' must not be empty.")]
    public async Task Validation_message_and_field_name_are_translated(string language, string expected)
    {
        _client.DefaultRequestHeaders.AcceptLanguage.ParseAdd(language);

        using var response = await _client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { email = AccountClient.NewEmail(), password = AccountClient.Password, displayName = "" },
            TestContext.Current.CancellationToken);

        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(
            TestContext.Current.CancellationToken);
        Assert.Equal([expected], problem!.Errors["DisplayName"]);
    }

    [Fact]
    public async Task Email_is_in_the_language_of_the_request()
    {
        var email = AccountClient.NewEmail();
        _client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("de");

        using var registered = await _client.RegisterAsync(email);

        var message = await factory.Inbox.ReadNewestAsync(email);
        Assert.Equal("Bestätige deine E-Mail für Bakšiš", message.Subject);
        Assert.StartsWith("Gib diesen Code in der Bakšiš-App ein", message.Text, StringComparison.Ordinal);
        Assert.Contains("Er gilt 30 Minuten.", message.Text, StringComparison.Ordinal);
    }
}
