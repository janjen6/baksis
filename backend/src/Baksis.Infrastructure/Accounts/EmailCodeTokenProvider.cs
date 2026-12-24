using System.Text.Json;
using Baksis.Domain.Accounts;
using Microsoft.AspNetCore.Identity;

namespace Baksis.Infrastructure.Accounts;

/// <summary>
/// Makes Identity use short codes instead of its long default tokens, which only fit in a link.
/// Each purpose has one row in UserTokens, so a new code replaces the old one.
/// </summary>
internal sealed class EmailCodeTokenProvider(TimeProvider timeProvider) : IUserTwoFactorTokenProvider<User>
{
    public const string Name = "EmailCode";

    public async Task<string> GenerateAsync(string purpose, UserManager<User> manager, User user)
    {
        var (plain, code) = EmailCode.Create(timeProvider.GetUtcNow());
        var result = await manager.SetAuthenticationTokenAsync(user, Name, purpose, JsonSerializer.Serialize(code));
        result.EnsureSucceeded();
        return plain;
    }

    public async Task<bool> ValidateAsync(string purpose, string token, UserManager<User> manager, User user)
    {
        var code = await FindAsync(purpose, manager, user);
        if (code is null || !code.Matches(token, timeProvider.GetUtcNow()))
        {
            return false;
        }

        // A code works once. If two requests use it together, the second one fails to save the user.
        return (await manager.RemoveAuthenticationTokenAsync(user, Name, purpose)).Succeeded;
    }

    public async Task<bool> CanGenerateAsync(string purpose, UserManager<User> manager, User user) =>
        await FindAsync(purpose, manager, user) is not { } code || code.CanBeReplaced(timeProvider.GetUtcNow());

    // These codes are not a second step at sign-in.
    public Task<bool> CanGenerateTwoFactorTokenAsync(UserManager<User> manager, User user) => Task.FromResult(false);

    private static async Task<EmailCode?> FindAsync(string purpose, UserManager<User> manager, User user) =>
        await manager.GetAuthenticationTokenAsync(user, Name, purpose) is { } json
            ? JsonSerializer.Deserialize<EmailCode>(json)
            : null;
}
