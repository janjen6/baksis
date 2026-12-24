namespace Baksis.Application.Accounts;

/// <summary>Limits shared by request validation, Identity and the database columns.</summary>
public static class AccountRules
{
    public const int EmailMaxLength = 256;

    public const int DisplayNameMaxLength = 100;

    public const int PasswordMinLength = 10;

    // Nobody types more, and hashing very long input only wastes server time.
    public const int PasswordMaxLength = 128;
}
