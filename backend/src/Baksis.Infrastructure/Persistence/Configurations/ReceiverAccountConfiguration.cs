using Baksis.Domain.Receivers;
using Baksis.Infrastructure.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Baksis.Infrastructure.Persistence.Configurations;

internal sealed class ReceiverAccountConfiguration : IEntityTypeConfiguration<ReceiverAccount>
{
    public void Configure(EntityTypeBuilder<ReceiverAccount> builder)
    {
        // The user id is the key, so a user can have only one.
        builder.HasKey(receiver => receiver.UserId);
        builder.Property(receiver => receiver.UserId).ValueGeneratedNever();
        builder.Property(receiver => receiver.StripeAccountId).HasMaxLength(255);

        builder.HasIndex(receiver => receiver.StripeAccountId).IsUnique();
        builder.HasOne<User>().WithOne()
            .HasForeignKey<ReceiverAccount>(receiver => receiver.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
