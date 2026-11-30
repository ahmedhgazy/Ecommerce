using System.IO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace EcommerceApi.Infrastructure.Data
{
    public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args)
        {
            // Build config to read connection string from API project
            // When running "dotnet ef" from Api project, CurrentDirectory is Api folder
            var basePath = Directory.GetCurrentDirectory();
            
            // If running from Infrastructure or elsewhere, adjust.
            // But we run: dotnet ef ... --startup-project . (in Api)
            
            var configuration = new ConfigurationBuilder()
                .SetBasePath(basePath) 
                .AddJsonFile("appsettings.json", optional: true)
                .AddJsonFile($"appsettings.Development.json", optional: true)
                .Build();

            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
            var connectionString = configuration.GetConnectionString("DefaultConnection");

            optionsBuilder.UseSqlServer(connectionString, b => b.MigrationsAssembly("EcommerceApi.Infrastructure"));

            return new AppDbContext(optionsBuilder.Options);
        }
    }
}
