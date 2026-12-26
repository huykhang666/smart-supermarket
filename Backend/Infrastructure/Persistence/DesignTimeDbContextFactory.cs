using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using System.IO;

namespace SmartSupermarket.Backend.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for SQL Server migrations.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var basePath = Directory.GetCurrentDirectory();
        
        // If running from solution root, navigate into Backend if needed
        var backendPath = Path.Combine(basePath, "Backend");
        if (Directory.Exists(backendPath) && File.Exists(Path.Combine(backendPath, "appsettings.json")))
        {
            basePath = backendPath;
        }

        var configuration = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .Build();

        var connectionString = configuration.GetConnectionString("SqlServerConnection")
            ?? @"Server=(localdb)\MSSQLLocalDB;Database=SmartSupermarketSqlServer;Integrated Security=true;TrustServerCertificate=true";

        var builder = new DbContextOptionsBuilder<AppDbContext>();
        builder.UseSqlServer(connectionString);

        return new AppDbContext(builder.Options);
    }
}
