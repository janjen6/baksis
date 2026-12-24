using Baksis.Application.Accounts;

namespace Baksis.Api.Admin;

/// <summary>
/// Makes an account an admin from the command line. The first admin cannot come from the API,
/// because only an admin could be allowed to do that.
/// </summary>
internal static class MakeAdminCommand
{
    public const string Name = "make-admin";

    public static async Task<int> RunAsync(IServiceProvider services, string email)
    {
        await using var scope = services.CreateAsyncScope();
        var isDone = await scope.ServiceProvider.GetRequiredService<IUserAccounts>().MakeAdminAsync(email);

        Console.WriteLine(isDone ? $"{email} is now an admin." : $"There is no account with the email {email}.");
        return isDone ? 0 : 1;
    }
}
