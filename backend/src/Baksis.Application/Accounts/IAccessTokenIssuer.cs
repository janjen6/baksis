namespace Baksis.Application.Accounts;

public interface IAccessTokenIssuer
{
    AccessToken Issue(Guid userId);
}

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt);
