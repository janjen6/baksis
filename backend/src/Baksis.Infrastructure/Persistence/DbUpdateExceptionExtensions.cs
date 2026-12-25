using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Baksis.Infrastructure.Persistence;

internal static class DbUpdateExceptionExtensions
{
    /// <summary>True when a unique index or primary key stopped the save.</summary>
    public static bool IsUniqueViolation(this DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
