using Baksis.Application.Accounts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Baksis.Infrastructure.Accounts;

internal sealed class UserAccounts(UserManager<User> userManager, TimeProvider timeProvider) : IUserAccounts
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

        if (result.Succeeded)
        {
            return ToProfile(user);
        }

        if (result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.DuplicateEmail)))
        {
            return null;
        }

        // Input is validated before it gets here, so any other error is a bug.
        throw new InvalidOperationException(
            $"Account was not created: {string.Join(", ", result.Errors.Select(error => error.Code))}.");
    }

    public async Task<UserProfile?> CheckPasswordAsync(string email, string password)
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
        return ToProfile(user);
    }

    public async Task<UserProfile?> FindAsync(Guid userId) =>
        await userManager.FindByIdAsync(userId.ToString()) is { } user ? ToProfile(user) : null;

    private static UserProfile ToProfile(User user) => new(user.Id, user.Email!, user.DisplayName);
}
