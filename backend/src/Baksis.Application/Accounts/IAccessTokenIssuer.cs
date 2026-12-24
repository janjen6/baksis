using Baksis.Domain.Accounts;

namespace Baksis.Application.Accounts;

public interface IAccessTokenIssuer
{
    AccessToken Issue(Guid userId, UserRole role);
}

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt);
