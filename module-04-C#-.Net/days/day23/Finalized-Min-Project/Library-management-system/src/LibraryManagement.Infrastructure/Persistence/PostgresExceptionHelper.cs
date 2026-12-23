using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace LibraryManagement.Infrastructure.Persistence;

internal static class PostgresExceptionHelper
{
    public static bool IsUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is PostgresException pg &&
        pg.SqlState == PostgresErrorCodes.UniqueViolation;

    public static bool IsExclusionViolation(DbUpdateException ex) =>
        ex.InnerException is PostgresException pg &&
        pg.SqlState == PostgresErrorCodes.ExclusionViolation;

    public static bool IsCheckViolation(DbUpdateException ex) =>
        ex.InnerException is PostgresException pg &&
        pg.SqlState == PostgresErrorCodes.CheckViolation;
}
