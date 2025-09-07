using Microsoft.EntityFrameworkCore;

namespace DotLab.API.Utils;

public static class ValidationUtils
{
    public static bool IsUniqueViolation(DbUpdateException ex)
        => ex.InnerException?.Message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase) == true;
}