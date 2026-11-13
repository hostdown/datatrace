using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using System.IO;

namespace Datatrace.Backend.Data
{
    public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args)
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            var builder = new DbContextOptionsBuilder<AppDbContext>();
            
            // Lee la cadena de conexión de SQLite desde appsettings.json
            var connectionString = configuration.GetConnectionString("DefaultConnection") 
                ?? "Data Source=datatrace.db";

            builder.UseSqlite(connectionString);

            return new AppDbContext(builder.Options);
        }
    }
}