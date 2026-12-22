using Baksis.Domain.TipCodes;
using Microsoft.EntityFrameworkCore;

namespace Baksis.Infrastructure.Persistence;

public sealed class BaksisDbContext(DbContextOptions<BaksisDbContext> options) : DbContext(options)
{
    public DbSet<TipCode> TipCodes => Set<TipCode>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BaksisDbContext).Assembly);
}
