namespace Baksis.Infrastructure.Email;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public string Host { get; init; } = "";

    public int Port { get; init; } = 587;

    /// <summary>Off only for the local test inbox, which has no certificate.</summary>
    public bool UseTls { get; init; } = true;

    public string? UserName { get; init; }

    /// <summary>A secret. It comes from user secrets or an environment variable, never from Git.</summary>
    public string Password { get; init; } = "";

    public string From { get; init; } = "";
}
