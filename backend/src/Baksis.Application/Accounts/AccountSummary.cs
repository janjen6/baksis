using Baksis.Domain.Accounts;

namespace Baksis.Application.Accounts;

/// <summary>What an admin sees in the list of accounts.</summary>
public sealed record AccountSummary(
    Guid Id,
    string Email,
    string DisplayName,
    UserRole Role,
    DateTimeOffset CreatedAt);
