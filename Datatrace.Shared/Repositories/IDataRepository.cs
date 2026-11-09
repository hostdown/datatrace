using Datatrace.Shared.Models;

namespace Datatrace.Shared.Repositories
{
    /// <summary>
    /// Interfaz que define las operaciones de persistencia para la telemetría del clúster.
    /// Aplica el principio Abierto/Cerrado (OCP) permitiendo cambiar la implementación
    /// (DataSet desconectado o Entity Framework conectado) sin modificar la API.
    /// </summary>
    public interface IDataRepository
    {
        // Identificador de la persistencia activa ("Connected" o "Disconnected")
        string PersistenceModeName { get; }

        // Obtiene todos los registros de telemetría de forma asíncrona
        Task<IEnumerable<TaskTelemetry>> GetAllAsync();

        // Busca un registro concreto por su ID primario
        Task<TaskTelemetry?> GetByIdAsync(int id);

        // Inserta un nuevo registro de telemetría
        Task AddAsync(TaskTelemetry telemetry);

        // Modifica un registro existente
        Task UpdateAsync(TaskTelemetry telemetry);

        // Elimina un registro por su ID
        Task DeleteAsync(int id);

        // Importación masiva de un lote de registros (para la carga del CSV de Kaggle)
        Task ImportBatchAsync(IEnumerable<TaskTelemetry> items);
    }
}