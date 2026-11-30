using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EcommerceApi.Infrastructure.Helpers;

/// <summary>
/// Helper class for identifying specific database exception types.
/// </summary>
public static class DbExceptionHelper
{
    /// <summary>
    /// Checks if the DbUpdateException is caused by a unique constraint violation.
    /// SQL Server error codes: 2627 (unique constraint), 2601 (unique index).
    /// </summary>
    public static bool IsUniqueConstraintViolation(DbUpdateException ex)
    {
        if (ex.InnerException == null)
            return false;

        // Best approach: check SqlException.Number for SQL Server
        if (ex.InnerException is SqlException sqlEx)
        {
            // 2627 = unique constraint violation
            // 2601 = unique index violation
            return sqlEx.Number == 2627 || sqlEx.Number == 2601;
        }

        // Fallback: check message text for cross-provider compatibility
        var message = ex.InnerException.Message;
        return message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("duplicate", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("2627") ||
               message.Contains("2601");
    }
}
