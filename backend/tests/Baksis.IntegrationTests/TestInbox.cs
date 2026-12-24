using System.Net.Http.Json;
using System.Text.RegularExpressions;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;

namespace Baksis.IntegrationTests;

/// <summary>A Mailpit container. The API sends it real emails, and tests read them like a user would.</summary>
public sealed partial class TestInbox : IAsyncDisposable
{
    private const int ContainerSmtpPort = 1025;
    private const int ContainerHttpPort = 8025;

    private readonly IContainer _container = new ContainerBuilder("axllent/mailpit:v1.35")
        .WithPortBinding(ContainerSmtpPort, assignRandomHostPort: true)
        .WithPortBinding(ContainerHttpPort, assignRandomHostPort: true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(
            request => request.ForPath("/readyz").ForPort(ContainerHttpPort)))
        .Build();

    private readonly HttpClient _client = new();

    public string Host => _container.Hostname;

    public int SmtpPort => _container.GetMappedPublicPort(ContainerSmtpPort);

    public Task StartAsync() => _container.StartAsync();

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _container.DisposeAsync();
    }

    public async Task<int> CountAsync(string email) => (await SearchAsync(email)).Count;

    /// <summary>Reads the code from the newest email sent to this address.</summary>
    public async Task<string> ReadCodeAsync(string email)
    {
        var newest = (await SearchAsync(email))[0];
        var message = await GetAsync<Message>($"message/{newest.ID}");
        return CodePattern().Match(message.Text).Value;
    }

    [GeneratedRegex("[A-Z0-9]{4}-[A-Z0-9]{4}")]
    private static partial Regex CodePattern();

    private async Task<IReadOnlyList<MessageSummary>> SearchAsync(string email) =>
        (await GetAsync<SearchResult>($"search?query={Uri.EscapeDataString($"to:\"{email}\"")}")).Messages;

    private async Task<T> GetAsync<T>(string path) =>
        (await _client.GetFromJsonAsync<T>(
            $"http://{Host}:{_container.GetMappedPublicPort(ContainerHttpPort)}/api/v1/{path}",
            TestContext.Current.CancellationToken))!;

    private sealed record SearchResult(IReadOnlyList<MessageSummary> Messages);

    private sealed record MessageSummary(string ID);

    private sealed record Message(string Text);
}
