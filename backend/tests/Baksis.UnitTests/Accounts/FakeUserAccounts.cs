using Baksis.Application;
using Baksis.Application.Accounts;
using Baksis.Domain.Accounts;

namespace Baksis.UnitTests.Accounts;

/// <summary>Knows one account, and only what the tested services ask about it.</summary>
internal sealed class FakeUserAccounts : IUserAccounts
{
    public UserProfile Profile { get; set; } = new(Guid.NewGuid(), "ana@example.com", "Ana", UserRole.User);

    public Task<UserProfile?> FindAsync(Guid userId) =>
        Task.FromResult(userId == Profile.Id ? Profile : null);

    public Task<UserProfile?> CreateAsync(string email, string password, string displayName) =>
        throw new NotSupportedException();

    public Task<PasswordCheck?> CheckPasswordAsync(string email, string password) =>
        throw new NotSupportedException();

    public Task<AddressedCode?> CreateConfirmationCodeAsync(string email) => throw new NotSupportedException();

    public Task<bool> ConfirmEmailAsync(string email, string code) => throw new NotSupportedException();

    public Task<AddressedCode?> CreatePasswordResetCodeAsync(string email) => throw new NotSupportedException();

    public Task<Guid?> ResetPasswordAsync(string email, string code, string newPassword) =>
        throw new NotSupportedException();

    public Task<Page<AccountSummary>> ListAsync(int page, int pageSize) => throw new NotSupportedException();

    public Task<UserProfile?> ChangeDisplayNameAsync(Guid userId, string displayName) =>
        throw new NotSupportedException();

    public Task<bool> DeleteAsync(Guid userId, string password) => throw new NotSupportedException();

    public Task<bool> MakeAdminAsync(string email) => throw new NotSupportedException();
}
