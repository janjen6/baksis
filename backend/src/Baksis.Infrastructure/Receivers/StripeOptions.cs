namespace Baksis.Infrastructure.Receivers;

/// <summary>Both keys are secrets. They come from user secrets or environment variables, never from Git.</summary>
public sealed class StripeOptions
{
    public const string SectionName = "Stripe";

    /// <summary>Without it the API still starts, but nobody can turn on receiving tips.</summary>
    public string SecretKey { get; init; } = "";

    /// <summary>Proves that a webhook comes from Stripe.</summary>
    public string WebhookSecret { get; init; } = "";

    /// <summary>Only for tests, which run against a fake Stripe.</summary>
    public string? ApiBase { get; init; }
}
