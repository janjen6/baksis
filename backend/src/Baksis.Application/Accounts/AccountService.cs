using Baksis.Application.Email;

namespace Baksis.Application.Accounts;

/// <summary>The steps around an account that also send an email.</summary>
public sealed class AccountService(IUserAccounts accounts, IEmailSender emails)
{
    /// <returns>The new account, or null when the email is already taken.</returns>
    public async Task<UserProfile?> RegisterAsync(string email, string password, string displayName)
    {
        var profile = await accounts.CreateAsync(email, password, displayName);
        if (profile is not null)
        {
            await SendConfirmationAsync(email);
        }

        return profile;
    }

    /// <summary>Does nothing when no code is due, and does not tell the caller, so it reveals no accounts.</summary>
    public async Task SendConfirmationAsync(string email)
    {
        if (await accounts.CreateConfirmationCodeAsync(email) is { } message)
        {
            await emails.SendAsync(
                message.Email, "Confirm your email for Bakšiš", CreateBody("confirm your email", message.Code));
        }
    }

    private static string CreateBody(string action, string code) =>
        $"""
        Use this code in the Bakšiš app to {action}:

        {code[..4]}-{code[4..]}

        It works for 30 minutes. If you did not ask for it, ignore this email and do not share the code.
        """;
}
