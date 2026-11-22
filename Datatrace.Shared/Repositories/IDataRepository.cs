using Datatrace.Shared.Models;

namespace Datatrace.Shared.Repositories
{
    public interface IDataRepository
    {
        // Identificador de la persistencia activa ("Connected" o "Disconnected")
        string PersistenceModeName { get; }

        Task<IEnumerable<TaskTelemetry>> GetAllAsync();

        Task<TaskTelemetry?> GetByIdAsync(int id);

        Task AddAsync(TaskTelemetry telemetry);

        Task UpdateAsync(TaskTelemetry telemetry);

        Task DeleteAsync(int id);

        // Importación masiva de un lote de registros (para la carga del CSV de Kaggle)
        Task ImportBatchAsync(IEnumerable<TaskTelemetry> items);
    }
}