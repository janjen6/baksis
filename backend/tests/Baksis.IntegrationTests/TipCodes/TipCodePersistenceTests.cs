using Baksis.Domain.TipCodes;
using Baksis.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Baksis.IntegrationTests.TipCodes;

public class TipCodePersistenceTests(BaksisApiFactory factory)
{
    [Fact]
    public async Task Tip_code_is_saved_and_read_back()
    {
        var ownerId = Guid.NewGuid();
        await SaveAsync("aaaa1111", ownerId);

        await using var scope = factory.Services.CreateAsyncScope();
        var saved = await scope.ServiceProvider.GetRequiredService<BaksisDbContext>()
            .TipCodes.SingleAsync(tipCode => tipCode.Code == "aaaa1111", TestContext.Current.CancellationToken);

        Assert.Equal(ownerId, saved.OwnerId);
        Assert.Equal(TipCodeOwnerType.User, saved.OwnerType);
        Assert.True(saved.IsActive);
    }

    [Fact]
    public async Task Database_rejects_a_duplicate_code()
    {
        await SaveAsync("bbbb2222", Guid.NewGuid());

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => SaveAsync("bbbb2222", Guid.NewGuid()));

        var postgresException = Assert.IsType<PostgresException>(exception.InnerException);
        Assert.Equal(PostgresErrorCodes.UniqueViolation, postgresException.SqlState);
    }

    [Fact]
    public async Task Owner_gets_a_new_code_only_after_the_old_one_is_deactivated()
    {
        var ownerId = Guid.NewGuid();
        await SaveAsync("cccc3333", ownerId);
        await Assert.ThrowsAsync<DbUpdateException>(() => SaveAsync("dddd4444", ownerId));

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<BaksisDbContext>();
            var old = await dbContext.TipCodes.SingleAsync(
                tipCode => tipCode.Code == "cccc3333", TestContext.Current.CancellationToken);
            old.Deactivate();
            await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await SaveAsync("dddd4444", ownerId);
    }

    private async Task SaveAsync(string code, Guid ownerId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BaksisDbContext>();
        dbContext.TipCodes.Add(new TipCode(code, TipCodeOwnerType.User, ownerId, DateTimeOffset.UtcNow));
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}
