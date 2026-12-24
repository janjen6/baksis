using Baksis.Application;
using Baksis.Application.Accounts;
using Baksis.Domain.Accounts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Baksis.Infrastructure.Accounts;

internal sealed class UserAccounts(
    UserManager<User> userManager,
    EmailCodeTokenProvider emailCodes,
    TimeProvider timeProvider) : IUserAccounts
{
    public async Task<UserProfile?> CreateAsync(string email, string password, string displayName)
    {
        var now = timeProvider.GetUtcNow();
        var user = new User
        {
            Id = Guid.CreateVersion7(now),
            UserName = email,
            Email = email,
            DisplayName = displayName,
            CreatedAt = now,
        };

        IdentityResult result;
        try
        {
            result = await userManager.CreateAsync(user, password);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Two requests with the same email passed Identity's check together. The unique index stopped the second.
            return null;
        }

        if (result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.DuplicateEmail)))
        {
            return null;
        }

        result.EnsureSucceeded();
        return ToProfile(user);
    }

    public async Task<PasswordCheck?> CheckPasswordAsync(string email, string password)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            // Spend the same time as for a real account, so the response time does not reveal who is registered.
            userManager.PasswordHasher.HashPassword(null!, password);
            return null;
        }

        var isCorrect = await userManager.CheckPasswordAsync(user, password);
        if (await userManager.IsLockedOutAsync(user))
        {
            return null;
        }

        if (!isCorrect)
        {
            await userManager.AccessFailedAsync(user);
            return null;
        }

        await userManager.ResetAccessFailedCountAsync(user);
        return new PasswordCheck(ToProfile(user), user.EmailConfirmed);
    }

    public async Task<AddressedCode?> CreateConfirmationCodeAsync(string email)
    {
        var user = await userManager.FindByEmailAsync(email);
        return user is { EmailConfirmed: false }
            && await emailCodes.CanGenerateAsync(UserManager<User>.ConfirmEmailTokenPurpose, userManager, user)
                ? new AddressedCode(user.Email!, await userManager.GenerateEmailConfirmationTokenAsync(user))
                : null;
    }

    public async Task<bool> ConfirmEmailAsync(string email, string code) =>
        await userManager.FindByEmailAsync(email) is { } user
        && (await userManager.ConfirmEmailAsync(user, code)).Succeeded;

    public async Task<AddressedCode?> CreatePasswordResetCodeAsync(string email)
    {
        var user = await userManager.FindByEmailAsync(email);
        return user is not null
            && await emailCodes.CanGenerateAsync(UserManager<User>.ResetPasswordTokenPurpose, userManager, user)
                ? new AddressedCode(user.Email!, await userManager.GeneratePasswordResetTokenAsync(user))
                : null;
    }

    public async Task<Guid?> ResetPasswordAsync(string email, string code, string newPassword)
    {
        if (await userManager.FindByEmailAsync(email) is not { } user)
        {
            return null;
        }

        // Whoever has the code owns the address, and is not the one who guessed passwords.
        // Identity saves these changes with the new password. If the code is wrong, it saves nothing.
        user.EmailConfirmed = true;
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;

        var result = await userManager.ResetPasswordAsync(user, code, newPassword);
        return result.Succeeded ? user.Id : null;
    }

    public async Task<UserProfile?> FindAsync(Guid userId) =>
        await userManager.FindByIdAsync(userId.ToString()) is { } user ? ToProfile(user) : null;

    public async Task<Page<AccountSummary>> ListAsync(int page, int pageSize)
    {
        var totalCount = await userManager.Users.CountAsync();
        var accounts = await userManager.Users
            .OrderByDescending(user => user.CreatedAt)
            .ThenBy(user => user.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(user => new AccountSummary(user.Id, user.Email!, user.DisplayName, user.Role, user.CreatedAt))
            .ToListAsync();

        return new Page<AccountSummary>(accounts, totalCount);
    }

    public async Task<bool> MakeAdminAsync(string email)
    {
        if (await userManager.FindByEmailAsync(email) is not { } user)
        {
            return false;
        }

        user.Role = UserRole.Admin;
        (await userManager.UpdateAsync(user)).EnsureSucceeded();
        return true;
    }

    private static UserProfile ToProfile(User user) => new(user.Id, user.Email!, user.DisplayName, user.Role);
}
