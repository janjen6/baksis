using Baksis.Application.TipCodes;
using Baksis.Domain.TipCodes;
using Baksis.UnitTests.Accounts;

namespace Baksis.UnitTests.TipCodes;

public class TipCodeServiceTests
{
    private readonly FakeUserAccounts _accounts = new();
    private readonly FakeTipCodeStore _store = new();
    private readonly TipCodeService _tipCodes;

    public TipCodeServiceTests() =>
        _tipCodes = new TipCodeService(_accounts, _store, new TipCodeGenerator(), TimeProvider.System);

    [Fact]
    public async Task When_another_request_saves_first_both_get_its_code()
    {
        _store.BeforeAdd = () => _store.Codes.Add(NewCode("faster11", _accounts.Profile.Id));

        Assert.Equal("faster11", await _tipCodes.GetOrCreateForUserAsync(_accounts.Profile.Id));
    }

    [Fact]
    public async Task When_a_code_is_taken_the_user_gets_another_one()
    {
        _store.RefusedAdds = 1;

        var code = await _tipCodes.GetOrCreateForUserAsync(_accounts.Profile.Id);

        Assert.Equal(Assert.Single(_store.Codes).Code, code);
    }

    [Fact]
    public async Task Deleted_account_gets_no_code()
    {
        Assert.Null(await _tipCodes.GetOrCreateForUserAsync(Guid.NewGuid()));
        Assert.Empty(_store.Codes);
    }

    private static TipCode NewCode(string code, Guid ownerId) =>
        new(code, TipCodeOwnerType.User, ownerId, DateTimeOffset.UtcNow);

    private sealed class FakeTipCodeStore : ITipCodeStore
    {
        public List<TipCode> Codes { get; } = [];

        /// <summary>Runs once, between the moment the service finds no code and the moment it saves one.</summary>
        public Action? BeforeAdd { get; set; }

        public int RefusedAdds { get; set; }

        public Task<TipCode?> FindActiveAsync(TipCodeOwnerType ownerType, Guid ownerId) =>
            Task.FromResult(Codes.SingleOrDefault(code => code.OwnerId == ownerId));

        public Task<TipCode?> FindActiveByCodeAsync(string code) => throw new NotSupportedException();

        public Task<bool> TryAddAsync(TipCode tipCode)
        {
            BeforeAdd?.Invoke();
            BeforeAdd = null;
            if (RefusedAdds-- > 0 || Codes.Any(code => code.OwnerId == tipCode.OwnerId))
            {
                return Task.FromResult(false);
            }

            Codes.Add(tipCode);
            return Task.FromResult(true);
        }
    }
}
