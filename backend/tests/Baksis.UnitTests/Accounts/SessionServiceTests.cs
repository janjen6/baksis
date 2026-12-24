using Baksis.Application.Accounts;
using Baksis.Domain.Accounts;
using Microsoft.Extensions.Time.Testing;

namespace Baksis.UnitTests.Accounts;

public class SessionServiceTests
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero));
    private readonly InMemoryRefreshTokenStore _store = new();
    private readonly SessionService _sessions;

    public SessionServiceTests() => _sessions = new SessionService(_store, new FakeAccessTokenIssuer(), _time);

    [Fact]
    public async Task Only_a_hash_of_the_refresh_token_is_stored()
    {
        var tokens = await _sessions.StartAsync(Guid.NewGuid());

        Assert.NotEqual(tokens.RefreshToken, Assert.Single(_store.Tokens).TokenHash);
    }

    [Fact]
    public async Task Session_that_is_used_regularly_does_not_expire()
    {
        var tokens = await _sessions.StartAsync(Guid.NewGuid());

        for (var month = 0; month < 3; month++)
        {
            _time.Advance(TimeSpan.FromDays(29));
            tokens = await _sessions.RefreshAsync(tokens!.RefreshToken);
            Assert.NotNull(tokens);
        }
    }

    [Fact]
    public async Task Session_that_is_not_used_for_30_days_expires()
    {
        var tokens = await _sessions.StartAsync(Guid.NewGuid());

        _time.Advance(RefreshToken.Lifetime);

        Assert.Null(await _sessions.RefreshAsync(tokens.RefreshToken));
    }

    [Fact]
    public async Task User_cannot_end_a_session_of_another_user()
    {
        var tokens = await _sessions.StartAsync(Guid.NewGuid());

        await _sessions.EndAsync(Guid.NewGuid(), tokens.RefreshToken);

        Assert.NotNull(await _sessions.RefreshAsync(tokens.RefreshToken));
    }

    private sealed class FakeAccessTokenIssuer : IAccessTokenIssuer
    {
        public AccessToken Issue(Guid userId) => new("access-token", DateTimeOffset.MaxValue);
    }

    // The rules that depend on PostgreSQL, such as two requests at once, are in the integration tests.
    private sealed class InMemoryRefreshTokenStore : IRefreshTokenStore
    {
        public List<RefreshToken> Tokens { get; } = [];

        public Task<RefreshToken?> FindByHashAsync(string tokenHash) =>
            Task.FromResult(Tokens.SingleOrDefault(token => token.TokenHash == tokenHash));

        public Task AddAsync(RefreshToken token)
        {
            Tokens.Add(token);
            return Task.CompletedTask;
        }

        public Task<bool> TrySaveRotationAsync(RefreshToken oldToken, RefreshToken newToken)
        {
            Tokens.Add(newToken);
            return Task.FromResult(true);
        }

        public Task RevokeFamilyAsync(Guid familyId, DateTimeOffset now)
        {
            Tokens.RemoveAll(token => token.FamilyId == familyId);
            return Task.CompletedTask;
        }
    }
}
