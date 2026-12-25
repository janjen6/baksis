using Baksis.Application.TipCodes;
using Baksis.Domain.TipCodes;
using Microsoft.Extensions.DependencyInjection;

namespace Baksis.IntegrationTests.TipCodes;

public class TipCodeStoreTests(BaksisApiFactory factory)
{
    [Fact]
    public async Task Second_active_code_of_one_owner_is_refused_and_the_store_still_works()
    {
        var ownerId = Guid.NewGuid();
        await using var scope = factory.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<ITipCodeStore>();

        Assert.True(await store.TryAddAsync(NewCode("eeee5555", ownerId)));
        Assert.False(await store.TryAddAsync(NewCode("ffff6666", ownerId)));

        var active = await store.FindActiveAsync(TipCodeOwnerType.User, ownerId);
        Assert.Equal("eeee5555", active?.Code);
        Assert.True(await store.TryAddAsync(NewCode("gggg7777", Guid.NewGuid())));
    }

    private static TipCode NewCode(string code, Guid ownerId) =>
        new(code, TipCodeOwnerType.User, ownerId, DateTimeOffset.UtcNow);
}
