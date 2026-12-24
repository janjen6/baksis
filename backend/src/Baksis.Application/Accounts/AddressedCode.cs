namespace Baksis.Application.Accounts;

/// <summary>
/// A code and the stored address it belongs to. It must go to that address and not to the one from the request,
/// because two different addresses can look equal in a search that ignores letter case.
/// </summary>
public sealed record AddressedCode(string Email, string Code);
