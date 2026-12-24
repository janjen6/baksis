namespace Baksis.Application.Accounts;

/// <summary>Stores accounts and checks passwords. No password or hash ever leaves the implementation.</summary>
public interface IUserAccounts
{
    /// <returns>The new account, or null when the email is already taken.</returns>
    Task<UserProfile?> CreateAsync(string email, string password, string displayName);

    /// <returns>The account, or null when the email, the password or a locked account does not allow sign-in.</returns>
    Task<UserProfile?> CheckPasswordAsync(string email, string password);

    Task<UserProfile?> FindAsync(Guid userId);

    /// <returns>One page of accounts, the newest first. The first page is number 1.</returns>
    Task<Page<AccountSummary>> ListAsync(int page, int pageSize);

    /// <returns>False when there is no account with this email.</returns>
    Task<bool> MakeAdminAsync(string email);
}
