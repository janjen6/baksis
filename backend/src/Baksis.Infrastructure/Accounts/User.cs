using Baksis.Domain.Accounts;
using Microsoft.AspNetCore.Identity;

namespace Baksis.Infrastructure.Accounts;

/// <summary>An account. Email, password hash and lockout fields come from ASP.NET Core Identity.</summary>
public sealed class User : IdentityUser<Guid>
{
    public required string DisplayName { get; set; }

    public UserRole Role { get; set; } = UserRole.User;

    public DateTimeOffset CreatedAt { get; init; }
}
