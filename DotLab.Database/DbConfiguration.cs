using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DotLab.Database;

public static class DbConfiguration
{
    public static void ConfigureDatabase(this IServiceCollection services, string? connectionString)
    {
        if (connectionString is null or "")
        {
            throw new ArgumentException("Connection string is required.");
        }
        
        services.AddDbContext<AppDbContext>(opt =>
            opt.UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention());
    }
}