namespace Baksis.Application.Accounts;

/// <summary>Stores accounts and checks passwords. No password or hash ever leaves the implementation.</summary>
public interface IUserAccounts
{
    /// <returns>The new account, or null when the email is already taken.</returns>
    Task<UserProfile?> CreateAsync(string email, string password, string displayName);

    /// <returns>The account, or null when the email or password is wrong or the account is locked.</returns>
    Task<PasswordCheck?> CheckPasswordAsync(string email, string password);

    /// <returns>A code, or null when there is no account, it is already confirmed or a code was just sent.</returns>
    Task<AddressedCode?> CreateConfirmationCodeAsync(string email);

    /// <returns>False when the code is wrong, expired or already used.</returns>
    Task<bool> ConfirmEmailAsync(string email, string code);

    /// <returns>A code, or null when there is no account or a code was just sent.</returns>
    Task<AddressedCode?> CreatePasswordResetCodeAsync(string email);

    /// <summary>Sets a new password, confirms the email and unlocks the account.</summary>
    /// <returns>The account id, or null when the code is wrong, expired or already used.</returns>
    Task<Guid?> ResetPasswordAsync(string email, string code, string newPassword);

    Task<UserProfile?> FindAsync(Guid userId);

    /// <returns>The changed account, or null when it no longer exists.</returns>
    Task<UserProfile?> ChangeDisplayNameAsync(Guid userId, string displayName);

    /// <summary>Deletes the account for good, together with its sessions and tip codes.</summary>
    /// <returns>False when the password is wrong, the account is locked or it no longer exists.</returns>
    Task<bool> DeleteAsync(Guid userId, string password);

    /// <returns>One page of accounts, the newest first. The first page is number 1.</returns>
    Task<Page<AccountSummary>> ListAsync(int page, int pageSize);

    /// <returns>False when there is no account with this email.</returns>
    Task<bool> MakeAdminAsync(string email);
}
