using Baksis.Domain.TipCodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Baksis.Infrastructure.Persistence.Configurations;

internal sealed class TipCodeConfiguration : IEntityTypeConfiguration<TipCode>
{
    public void Configure(EntityTypeBuilder<TipCode> builder)
    {
        builder.Property(tipCode => tipCode.Id).ValueGeneratedNever();
        builder.Property(tipCode => tipCode.Code).HasMaxLength(TipCode.CodeLength);
        builder.Property(tipCode => tipCode.OwnerType).HasConversion<string>().HasMaxLength(20);

        // The database, not the application, guarantees that a code is never issued twice.
        builder.HasIndex(tipCode => tipCode.Code).IsUnique();

        // Only active codes count, so an owner can get a new code after the old one is deactivated.
        builder.HasIndex(tipCode => new { tipCode.OwnerType, tipCode.OwnerId })
            .IsUnique()
            .HasFilter("\"IsActive\"");
    }
}
