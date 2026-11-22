using Microsoft.EntityFrameworkCore;
using Datatrace.Shared.Models;

namespace Datatrace.Backend.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<TaskTelemetry> TelemetryEntries { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            modelBuilder.Entity<TaskTelemetry>().ToTable("TaskTelemetry");
        }
    }
}