using Baksis.Application.Accounts;
using Baksis.Infrastructure.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Baksis.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.Property(user => user.Id).ValueGeneratedNever();
        builder.Property(user => user.Email).HasMaxLength(AccountRules.EmailMaxLength).IsRequired();
        builder.Property(user => user.DisplayName).HasMaxLength(AccountRules.DisplayNameMaxLength);

        // Identity checks this in code only. The index also stops two registrations at the same moment.
        builder.HasIndex(user => user.NormalizedEmail).HasDatabaseName("EmailIndex").IsUnique();
    }
}
