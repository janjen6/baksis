namespace Baksis.Api.Receivers;

/// <param name="Url">Stripe's page. It opens personal data, so show it only to the user who asked for it.</param>
public sealed record OnboardingLink(string Url);
