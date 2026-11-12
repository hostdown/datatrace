using Microsoft.EntityFrameworkCore;
using Datatrace.Shared.Models;
using Datatrace.Shared.Repositories;
using Datatrace.Backend.Data;

namespace Datatrace.Backend.Repositories
{
    /// <summary>
    /// Implementación de persistencia relacional conectada utilizando Entity Framework Core.
    /// Cumple con la interfaz IDataRepository (Principio Abierto/Cerrado).
    /// </summary>
    public class ConnectedEfRepository : IDataRepository
    {
        private readonly AppDbContext _context;

        public string PersistenceModeName => "Connected (EF Core)";

        // Inyección de dependencias del DbContext
        public ConnectedEfRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<TaskTelemetry>> GetAllAsync()
        {
            return await _context.TelemetryEntries.AsNoTracking().ToListAsync();
        }

        public async Task<TaskTelemetry?> GetByIdAsync(int id)
        {
            return await _context.TelemetryEntries.FindAsync(id);
        }

        public async Task AddAsync(TaskTelemetry telemetry)
        {
            await _context.TelemetryEntries.AddAsync(telemetry);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(TaskTelemetry telemetry)
        {
            _context.TelemetryEntries.Update(telemetry);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var entity = await GetByIdAsync(id);
            if (entity != null)
            {
                _context.TelemetryEntries.Remove(entity);
                await _context.SaveChangesAsync();
            }
        }

        public async Task ImportBatchAsync(IEnumerable<TaskTelemetry> items)
        {
            // Inserción en lote optimizada para grandes volúmenes de datos
            await _context.TelemetryEntries.AddRangeAsync(items);
            await _context.SaveChangesAsync();
        }
    }
}