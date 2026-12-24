using Baksis.Application.Email;
using Microsoft.Extensions.Localization;

namespace Baksis.Application.Accounts;

/// <summary>The steps around an account that also send an email.</summary>
public sealed class AccountService(
    IUserAccounts accounts,
    SessionService sessions,
    IEmailSender emails,
    IStringLocalizer<Texts> texts)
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
                message.Email,
                texts["Confirm your email for Bakšiš"],
                CreateBody(texts["Use this code in the Bakšiš app to confirm your email:"], message.Code));
        }
    }

    /// <summary>Does nothing when no code is due, and does not tell the caller, so it reveals no accounts.</summary>
    public async Task SendPasswordResetAsync(string email)
    {
        if (await accounts.CreatePasswordResetCodeAsync(email) is { } message)
        {
            await emails.SendAsync(
                message.Email,
                texts["Reset your Bakšiš password"],
                CreateBody(texts["Use this code in the Bakšiš app to set a new password:"], message.Code));
        }
    }

    /// <returns>False when the code is wrong, expired or already used.</returns>
    public async Task<bool> ResetPasswordAsync(string email, string code, string newPassword)
    {
        if (await accounts.ResetPasswordAsync(email, code, newPassword) is not { } userId)
        {
            return false;
        }

        // Someone who knew the old password may still be signed in.
        await sessions.EndAllAsync(userId);
        return true;
    }

    private string CreateBody(string instruction, string code) =>
        $"""
        {instruction}

        {code[..4]}-{code[4..]}

        {texts["It works for 30 minutes. If you did not ask for it, ignore this email and do not share the code."]}
        """;
}
