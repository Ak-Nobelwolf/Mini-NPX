using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MiniNpx.Infrastructure.Persistence;

/// <summary>
/// Design-time factory so `dotnet ef` works without launching the UI.
/// Uses the same default connection string as the app.
/// </summary>
public class AppDbContextDesignFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public const string DefaultConnectionString =
        @"Server=localhost;Database=MiniNpx;Trusted_Connection=True;TrustServerCertificate=True";

    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(DefaultConnectionString)
            .Options;

        return new AppDbContext(options);
    }
}
