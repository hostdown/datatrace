using Microsoft.EntityFrameworkCore;
using Datatrace.Shared.Models;

namespace Datatrace.Backend.Data
{
    /// <summary>
    /// Contexto de Entity Framework Core para la persistencia relacional conectada.
    /// Mapea la clase TaskTelemetry con la tabla de base de datos.
    /// </summary>
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        // Representa la tabla de registros de telemetría en la base de datos
        public DbSet<TaskTelemetry> TelemetryEntries { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            // Mapeo explícito a la tabla 'TaskTelemetry'
            modelBuilder.Entity<TaskTelemetry>().ToTable("TaskTelemetry");
        }
    }
}