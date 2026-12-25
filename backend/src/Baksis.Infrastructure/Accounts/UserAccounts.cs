using Baksis.Application;
using Baksis.Application.Accounts;
using Baksis.Domain.Accounts;
using Baksis.Domain.TipCodes;
using Baksis.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Baksis.Infrastructure.Accounts;

internal sealed class UserAccounts(
    UserManager<User> userManager,
    EmailCodeTokenProvider emailCodes,
    BaksisDbContext dbContext,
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

        return await IsPasswordCorrectAsync(user, password)
            ? new PasswordCheck(ToProfile(user), user.EmailConfirmed)
            : null;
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

    public async Task<UserProfile?> ChangeDisplayNameAsync(Guid userId, string displayName)
    {
        if (await userManager.FindByIdAsync(userId.ToString()) is not { } user)
        {
            return null;
        }

        user.DisplayName = displayName;
        (await userManager.UpdateAsync(user)).EnsureSucceeded();
        return ToProfile(user);
    }

    public async Task<bool> DeleteAsync(Guid userId, string password)
    {
        if (await userManager.FindByIdAsync(userId.ToString()) is not { } user
            || !await IsPasswordCorrectAsync(user, password))
        {
            return false;
        }

        // A tip code can belong to a user or a venue, so it has no foreign key that would delete it with the account.
        // Identity uses the same DbContext, so its save below deletes the codes and the account in one transaction.
        dbContext.TipCodes.RemoveRange(await dbContext.TipCodes
            .Where(tipCode => tipCode.OwnerType == TipCodeOwnerType.User && tipCode.OwnerId == userId)
            .ToListAsync());

        // The database deletes the refresh tokens together with the account.
        (await userManager.DeleteAsync(user)).EnsureSucceeded();
        return true;
    }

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

    /// <summary>Counts wrong passwords and locks the account after too many, wherever the password is asked for.</summary>
    private async Task<bool> IsPasswordCorrectAsync(User user, string password)
    {
        var isCorrect = await userManager.CheckPasswordAsync(user, password);
        if (await userManager.IsLockedOutAsync(user))
        {
            return false;
        }

        if (!isCorrect)
        {
            await userManager.AccessFailedAsync(user);
            return false;
        }

        await userManager.ResetAccessFailedCountAsync(user);
        return true;
    }

    private static UserProfile ToProfile(User user) => new(user.Id, user.Email!, user.DisplayName, user.Role);
}
