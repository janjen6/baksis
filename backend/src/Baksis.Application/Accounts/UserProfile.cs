using Baksis.Domain.Accounts;

namespace Baksis.Application.Accounts;

public sealed record UserProfile(Guid Id, string Email, string DisplayName, UserRole Role);
