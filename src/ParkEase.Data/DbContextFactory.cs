using System;
using System.IO;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ParkEase.Data;

public static class DbContextFactory
{
    public static ParkEaseDbContext CreateDbContext(string[]? args = null)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        string? connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? Environment.GetEnvironmentVariable("STUDIOFLOW_DB_CONNECTION")
            ?? "server=localhost;database=studioflow_db;user=root;password=";

        var optionsBuilder = new DbContextOptionsBuilder<ParkEaseDbContext>();
        
        // Use MySQL with auto-detect version
        var serverVersion = ServerVersion.AutoDetect(connectionString);
        optionsBuilder.UseMySql(connectionString, serverVersion);

        return new ParkEaseDbContext(optionsBuilder.Options);
    }
}
