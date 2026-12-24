using Baksis.Domain.Accounts;
using Baksis.Infrastructure.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Baksis.Infrastructure.Persistence.Configurations;

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.Property(token => token.Id).ValueGeneratedNever();

        // SHA-256 written as hexadecimal text.
        builder.Property(token => token.TokenHash).HasMaxLength(64);

        // EF Core updates the row only if RevokedAt is still what it read, so a token cannot be used twice.
        builder.Property(token => token.RevokedAt).IsConcurrencyToken();

        builder.HasIndex(token => token.TokenHash).IsUnique();
        builder.HasIndex(token => token.FamilyId);
        builder.HasOne<User>().WithMany().HasForeignKey(token => token.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
