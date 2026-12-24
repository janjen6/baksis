namespace Baksis.Application.Accounts;

/// <summary>The password was correct. The caller still decides what an unconfirmed account may do.</summary>
public sealed record PasswordCheck(UserProfile User, bool IsEmailConfirmed);
