using System.Text.Json.Nodes;

namespace Baksis.IntegrationTests;

/// <param name="Request">What the API sent when it opened the account.</param>
public sealed record FakeAccount(string Id, JsonObject Request)
{
    /// <summary>"active" means that Stripe finished its checks and the user can receive tips.</summary>
    public string CardPayments { get; set; } = "restricted";
}
