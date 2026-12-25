using Baksis.Domain.Accounts;
using Baksis.Domain.Receivers;
using Baksis.Domain.TipCodes;
using Baksis.Infrastructure.Accounts;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Baksis.Infrastructure.Persistence;

public sealed class BaksisDbContext(DbContextOptions<BaksisDbContext> options)
    : IdentityUserContext<User, Guid>(options)
{
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<TipCode> TipCodes => Set<TipCode>();

    public DbSet<ReceiverAccount> ReceiverAccounts => Set<ReceiverAccount>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Without this the tables would be called AspNetUserClaims, AspNetUserLogins and AspNetUserTokens.
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens");

        builder.ApplyConfigurationsFromAssembly(typeof(BaksisDbContext).Assembly);
    }
}
