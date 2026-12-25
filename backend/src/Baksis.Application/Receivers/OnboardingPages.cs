namespace Baksis.Application.Receivers;

/// <summary>Where Stripe sends the user next.</summary>
/// <param name="Finished">The user completed Stripe's form or left it.</param>
/// <param name="Expired">The link was already used or is too old.</param>
public sealed record OnboardingPages(string Finished, string Expired);
